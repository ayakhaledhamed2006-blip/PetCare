import { expect, Page } from "@playwright/test";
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
async function signUpVet(page: Page) {
  const v = accounts.vet;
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
async function signOut(page: Page) {
  await openMenuIfFolded(page);
  await page.getByRole("button", { name: "Sign out" }).first().click();
  await expect(page).toHaveURL(/:\d+\/$|\/Home/);
}

// The admin approves the test veterinarian.
async function approveVet(page: Page) {
  await signOut(page);
  await loginAsAdmin(page);
  await page.goto(`/Admin/Vets?search=${encodeURIComponent(accounts.vet.email)}`);
  await page.getByRole("main").locator("a[href*='/Admin/Vets/Details']").first().click();
  await page.waitForURL(/\/Admin\/Vets\/Details/); // loaded, so the confirmation dialog is ready
  await page.getByRole("button", { name: "Approve" }).click();
  await page.getByRole("dialog").getByRole("button", { name: "Approve" }).click();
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
