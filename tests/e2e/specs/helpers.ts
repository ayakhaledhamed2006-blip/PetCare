import { Browser, expect, Locator, Page } from "@playwright/test";
import * as fs from "fs";
import * as path from "path";

// Test accounts of the test database (not in git; see test-accounts.example.json).
export const accounts = JSON.parse(
  fs.readFileSync(path.join(__dirname, "..", "test-accounts.json"), "utf8"));

// Fills and sends the real sign-in form. Returns true if the site accepted the account.
export async function submitLogin(page: Page, email: string, password: string) {
  await page.goto("/Account/Login");
  await page.getByLabel("Email").fill(email);
  await page.getByLabel("Password", { exact: true }).fill(password);
  const answer = page.waitForResponse((r) => r.request().method() === "POST" && r.url().includes("/Account/Login"));
  await page.getByRole("button", { name: "Sign in" }).click();
  const accepted = (await answer).status() === 302; // the server redirects only after a correct login
  if (accepted) await page.waitForURL((url) => !url.pathname.startsWith("/Account/Login"));
  return accepted;
}

// Signs up a new pet owner through the real form.
export async function signUpOwner(page: Page, name: string, email: string, phone: string, password: string) {
  await page.goto("/Account/RegisterOwner");
  await page.getByLabel("Full name").fill(name);
  await page.getByLabel("Email").fill(email);
  await page.getByLabel("Phone number").fill(phone);
  await page.getByLabel("Password", { exact: true }).fill(password);
  await page.getByLabel("Confirm password").fill(password);
  await page.getByRole("button", { name: "Create account" }).click();
}

// Signs in as the test pet owner and waits for the dashboard.
// The first run creates the owner account.
export async function loginAsOwner(page: Page) {
  const o = accounts.owner;
  if (!(await submitLogin(page, o.email, o.password))) {
    await signUpOwner(page, o.name, o.email, o.phone, o.password);
  }
  await expect(page).toHaveURL(/\/Owner\/Dashboard|\/Owner$/);
}

export async function loginAsAdmin(page: Page) {
  await submitLogin(page, accounts.admin.email, accounts.admin.password);
  await expect(page).toHaveURL(/\/Admin/);
}

// Applies as a veterinarian through the real form. Each document is a tiny PDF.
export async function signUpVet(page: Page, v = accounts.vet) {
  const pdf = { name: "document.pdf", mimeType: "application/pdf", buffer: Buffer.from("%PDF-1.4 test document") };
  await page.goto("/Account/RegisterVet");
  await page.getByLabel("Full name").fill(v.name);
  await page.getByLabel("Email").fill(v.email);
  await page.getByLabel("Phone number").fill(v.phone);
  await page.getByLabel("Password", { exact: true }).fill(v.password);
  await page.getByLabel("Confirm password").fill(v.password);
  await page.getByLabel("Specialization").fill("Small animal medicine");
  await page.getByLabel("Years of experience").fill("5");
  for (const label of ["CV (PDF or image)", "Veterinary certificate", "ID card"]) {
    await page.getByLabel(label).setInputFiles(pdf);
  }
  await page.getByRole("button", { name: "Submit application" }).click();
  await expect(page).toHaveURL(/\/Account\/PendingApproval/);
}

// Signs out with the button and waits until the home page opens.
export async function signOut(page: Page) {
  await openMenuIfFolded(page);
  await page.getByRole("button", { name: "Sign out" }).first().click();
  await expect(page).toHaveURL(/:\d+\/$|\/Home/);
}

// The signed-in admin opens the application of a veterinarian.
export async function openVetApplication(page: Page, email: string) {
  await page.goto(`/Admin/Vets?search=${encodeURIComponent(email)}`);
  await page.getByRole("main").locator("a[href*='/Admin/Vets/Details']").first().click();
  await page.waitForURL(/\/Admin\/Vets\/Details/); // loaded, so the confirmation dialog is ready
}

// Presses a button that asks for confirmation, then confirms in the dialog.
export async function pressAndConfirm(page: Page, button: Locator, confirmName: string) {
  await button.click();
  await page.getByRole("dialog").getByRole("button", { name: confirmName, exact: true }).click();
}

// The admin approves the test veterinarian.
async function approveVet(page: Page) {
  await signOut(page);
  await loginAsAdmin(page);
  await openVetApplication(page, accounts.vet.email);
  await pressAndConfirm(page, page.getByRole("button", { name: "Approve application" }), "Approve");
  await expect(page.getByText("Application approved.").first()).toBeVisible(); // wait until the approval is saved
  await signOut(page);
}

// Signs in as the test veterinarian and waits for the dashboard.
// The first run creates the account, and the admin approves it.
export async function loginAsVet(page: Page) {
  const v = accounts.vet;
  if (!(await submitLogin(page, v.email, v.password))) await signUpVet(page);
  if (page.url().includes("/Account/PendingApproval")) {
    await approveVet(page);
    await submitLogin(page, v.email, v.password);
  }
  await expect(page).toHaveURL(/\/Vet\/Dashboard|\/Vet$/);
}

// On a phone the menus are folded; open them before clicking a link.
export async function openMenuIfFolded(page: Page) {
  // Wide screens (992 px and more) always show the menus.
  if ((page.viewportSize()?.width ?? 1280) >= 992) return;
  for (const name of ["Toggle menu", "Open menu"]) {
    const button = page.getByRole("button", { name });
    if (await button.isVisible()) await button.click();
  }
}

// Every href of the links inside a part of the page, without #fragments.
export async function hrefsIn(page: Page, part: ReturnType<Page["getByRole"]>) {
  const hrefs = await part.getByRole("link").evaluateAll(
    (els) => els.map((a) => (a.getAttribute("href") ?? "").split("#")[0] || "/"));
  return [...new Set(hrefs)];
}

// A unique value for each run, so no run depends on the data of the run before.
export const runId = () => Date.now().toString(36);

// A second person at the same time: a new window with its own sign-in.
export async function newWindow(browser: Browser, signIn?: (page: Page) => Promise<void>) {
  const context = await browser.newContext();
  const page = await context.newPage();
  if (signIn) await signIn(page);
  return page;
}

export const twoDigits = (n: number) => String(n).padStart(2, "0");

// A date as yyyy-mm-dd, the format of a date field.
export const toDateInput = (d: Date) => `${d.getFullYear()}-${twoDigits(d.getMonth() + 1)}-${twoDigits(d.getDate())}`;

// Adds a pet of the signed-in owner through the real form. Returns after the form is sent.
export async function fillPetForm(page: Page, name: string, dateOfBirth = "2023-05-10") {
  await page.goto("/Owner/Pets/Create");
  await page.getByLabel("Name").fill(name);
  await page.getByLabel("Type").selectOption("Dog");
  await page.getByLabel("Breed").fill("Baladi");
  await page.getByLabel("Date of birth").fill(dateOfBirth);
  await page.getByRole("button", { name: "Add pet" }).click();
}

export async function addPet(page: Page, name: string) {
  await fillPetForm(page, name);
  await expect(page).toHaveURL(/\/Owner\/Pets\/Details/);
}

// Fills and sends the booking form for the test vet. `when` is a local time, such as 2027-01-15T10:00.
export async function sendBooking(page: Page, petName: string, when: string) {
  await page.goto("/Owner/Appointments/Book");
  // By id, not by label: the "Veterinarian" label is not connected to its list (BUG-007).
  const vets = page.locator("#vetSelect");
  const vet = vets.locator("option", { hasText: accounts.vet.name }).first();
  await vets.selectOption((await vet.getAttribute("value"))!);
  await page.getByLabel("Pet", { exact: true }).selectOption({ label: petName });
  await page.getByLabel("Date and time").fill(when);
  await page.getByLabel("Reason for the visit").fill("Yearly checkup");
  await page.getByRole("button", { name: "Send request" }).click();
}

// A random half hour, 5 to 100 days from now, between 08:00 and 20:00.
export function randomSlot() {
  const d = new Date();
  d.setDate(d.getDate() + 5 + Math.floor(Math.random() * 95));
  const hour = 8 + Math.floor(Math.random() * 12);
  return `${toDateInput(d)}T${twoDigits(hour)}:${Math.random() < 0.5 ? "00" : "30"}`;
}

// Books an appointment with the test vet at a free time. Returns the id of the appointment.
export async function bookAppointment(page: Page, petName: string) {
  for (let i = 0; i < 5; i++) {
    await sendBooking(page, petName, randomSlot());
    const sent = page.getByText("Consultation request sent.");
    await expect(sent.or(page.getByText("That time is already taken.")).first()).toBeVisible();
    if (await sent.first().isVisible()) return appointmentId(page);
  }
  throw new Error("No free time was found after 5 tries.");
}

export const appointmentId = (page: Page) => page.url().match(/\/Appointments\/Details\/(\d+)/)![1];
