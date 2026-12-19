import { execFileSync } from "child_process";
import { test, expect, Browser, Page } from "@playwright/test";
import {
  accounts, addPet, appointmentId, fillPetForm, loginAsAdmin, loginAsOwner, loginAsVet, newWindow,
  pressAndConfirm, runId, sendBooking, signOut, signUpOwner, submitLogin, toDateInput,
} from "./helpers";

// The manual black box test cases of Phase 3, with the same IDs, steps and expected results.
// Run: npx playwright test --project=phase3

// ---------------------------------------------------------------------------
// R-1: date of birth (Table 3.3, equivalence partitions and boundary values).
// The rule depends on today, so each case keeps the distance between its date and
// the day of the manual run (16/12/2026; TC11 and TC12: 17/12/2026).
// `manual` is the date we typed by hand on that day.
// ---------------------------------------------------------------------------

// The day `months` months before today, plus `plusDays` days. Short months use their last day.
function birthDate(months: number, plusDays = 0) {
  const now = new Date();
  const d = new Date(now.getFullYear(), now.getMonth() - months, 1);
  const lastDay = new Date(d.getFullYear(), d.getMonth() + 1, 0).getDate();
  d.setDate(Math.min(now.getDate(), lastDay) + plusDays);
  return toDateInput(d);
}

const accepted = [
  { id: "TC02", manual: "16/12/2026", months: 0, plusDays: 0, age: "Under 1 month" },
  { id: "TC03", manual: "17/11/2026", months: 1, plusDays: 1, age: "Under 1 month" },
  { id: "TC04", manual: "16/11/2026", months: 1, plusDays: 0, age: "1 month" },
  { id: "TC05", manual: "17/10/2026", months: 2, plusDays: 1, age: "1 month" },
  { id: "TC06", manual: "16/10/2026", months: 2, plusDays: 0, age: "2 months" },
  { id: "TC07", manual: "16/06/2026", months: 6, plusDays: 0, age: "6 months" },
  { id: "TC08", manual: "17/12/2024", months: 24, plusDays: 1, age: "23 months" },
  { id: "TC09", manual: "16/12/2024", months: 24, plusDays: 0, age: "2 years" },
  { id: "TC10", manual: "16/12/2021", months: 60, plusDays: 0, age: "5 years" },
  { id: "TC11", manual: "17/12/1986", months: 480, plusDays: 0, age: "40 years" },
];

test("TC01 a date of birth of tomorrow is rejected (manual: 17/12/2026)", async ({ page }) => {
  const name = `TC01 ${runId()}`;
  await loginAsOwner(page);
  await fillPetForm(page, name, birthDate(0, 1));
  await expect(page.getByText(`Please enter a value less than or equal to ${birthDate(0)}.`)).toBeVisible();
  await expectPetNotSaved(page, name);
});

for (const c of accepted) {
  test(`${c.id} the age is "${c.age}" (manual: ${c.manual})`, async ({ page }) => {
    await loginAsOwner(page);
    await fillPetForm(page, `${c.id} ${runId()}`, birthDate(c.months, c.plusDays));
    await expect(page).toHaveURL(/\/Owner\/Pets\/Details/);
    await expect(page.getByText(`${c.age} old`, { exact: true })).toBeVisible();
  });
}

test("TC12 a date of birth of 40 years and one day ago is rejected (manual: 16/12/1986)", async ({ page }) => {
  const name = `TC12 ${runId()}`;
  await loginAsOwner(page);
  await fillPetForm(page, name, birthDate(480, -1));
  // First the browser refuses the date, because the date field has a minimum.
  await expect(page.getByText(`Please enter a value greater than or equal to ${birthDate(480)}.`)).toBeVisible();
  // Without the minimum the form reaches the server, and the site answers with the message of the manual run.
  await page.getByLabel("Date of birth").evaluate((el) => el.removeAttribute("min"));
  await page.getByRole("button", { name: "Add pet" }).click();
  await expect(page.getByText("The date of birth cannot be more than 40 years ago.")).toBeVisible();
  await expectPetNotSaved(page, name);
});

async function expectPetNotSaved(page: Page, name: string) {
  await expect(page).toHaveURL(/\/Owner\/Pets\/Create/);
  await page.goto(`/Owner/Pets?search=${encodeURIComponent(name)}`);
  await expect(page.getByRole("heading", { name, exact: true })).toHaveCount(0);
}

// ---------------------------------------------------------------------------
// R-2: login (Table 3.5, decision table)
// ---------------------------------------------------------------------------

test("R1 an email that is not registered is refused", async ({ page }) => {
  await submitLogin(page, `nobody.${runId()}@petcare.test`, "Any-password-1");
  await expect(page.getByText("Incorrect email or password.")).toBeVisible();
  await expect(page).toHaveURL(/\/Account\/Login/);
});

test("R2 a suspended account is refused with the correct password", async ({ page }) => {
  const email = await newOwnerAccount(page);
  await loginAsAdmin(page);
  await page.goto(`/Admin/Users?search=${encodeURIComponent(email)}`);
  await page.getByRole("button", { name: "Suspend", exact: true }).click();
  await page.getByLabel("Reason").fill("To many attempts to login with wrong password"); // the reason of the manual run
  await page.getByRole("button", { name: "Suspend account" }).click();
  await expect(page.getByText("Account suspended.").first()).toBeVisible();
  await signOut(page);

  expect(await submitLogin(page, email, accounts.owner.password)).toBe(false);
  await expect(page.getByText(
    "This account is suspended. Reason: To many attempts to login with wrong password")).toBeVisible();
});

test("R3 after 5 wrong passwords the correct password is refused", async ({ page }) => {
  const email = await newOwnerAccount(page);
  for (let i = 0; i < 5; i++) expect(await submitLogin(page, email, "Wrong-password-1")).toBe(false);
  expect(await submitLogin(page, email, accounts.owner.password)).toBe(false);
  await expect(page.getByText("Too many failed attempts. Try again in 10 minutes.")).toBeVisible();
});

test("R4 a registered email with a wrong password is refused", async ({ page }) => {
  const email = await newOwnerAccount(page);
  expect(await submitLogin(page, email, "Wrong-password-1")).toBe(false);
  await expect(page.getByText("Incorrect email or password.")).toBeVisible();
});

test("R5 a registered email with the correct password opens the dashboard", async ({ page }) => {
  const email = await newOwnerAccount(page);
  expect(await submitLogin(page, email, accounts.owner.password)).toBe(true);
  await expect(page).toHaveURL(/\/Owner/);
  await expect(page.getByRole("heading", { name: "Hello, Omar" })).toBeVisible();
});

// A new account for each test, so a suspended or locked account never stops another test.
async function newOwnerAccount(page: Page) {
  const email = `omar.${runId()}@petcare.test`;
  await signUpOwner(page, "Omar Test", email, "01022223333", accounts.owner.password);
  await expect(page).toHaveURL(/\/Owner/);
  await signOut(page);
  return email;
}

// ---------------------------------------------------------------------------
// R-4: completing an appointment (Table 3.6, decision table)
// The appointment is three days from today at 10:00, as in the manual run.
// ---------------------------------------------------------------------------

test("AP01 an approved appointment cannot be completed before its start time", async ({ page, browser }) => {
  test.slow();
  const { id, vetPage } = await bookInThreeDays(page, browser);
  try {
    await vetPage.getByRole("button", { name: "Approve appointment" }).click();
    await expect(vetPage.getByText("Appointment approved.").first()).toBeVisible();
    await pressAndConfirm(vetPage, vetPage.getByRole("button", { name: "Mark as completed" }), "Complete");
    await expect(vetPage.getByText("This appointment has not started yet.").first()).toBeVisible();
    await expectStatus(page, id, "Approved");
  } finally { await cancelAppointment(page, id); }
});

test("AP02 an appointment that is not approved cannot be completed", async ({ page, browser }) => {
  test.slow();
  const { id, vetPage } = await bookInThreeDays(page, browser);
  try {
    // The page has no button for this case, so the request goes directly to the server.
    await expect(vetPage.getByRole("button", { name: "Mark as completed" })).toHaveCount(0);
    const token = await vetPage.locator("input[name=__RequestVerificationToken]").first().inputValue();
    const response = await vetPage.request.post("/Vet/Appointments/Complete", { form: { id, __RequestVerificationToken: token } });
    expect(await response.text()).toContain("Only approved appointments can be completed.");
    await expectStatus(page, id, "Requested");
  } finally { await cancelAppointment(page, id); }
});

test("AP03 an approved appointment is completed after its start time", async ({ page, browser }) => {
  test.slow();
  const { id, vetPage } = await bookInThreeDays(page, browser);
  await vetPage.getByRole("button", { name: "Approve appointment" }).click();
  await expect(vetPage.getByText("Appointment approved.").first()).toBeVisible();
  moveToYesterday(id); // nobody can book in the past, so the test database moves the appointment
  await vetPage.reload();
  await pressAndConfirm(vetPage, vetPage.getByRole("button", { name: "Mark as completed" }), "Complete");
  await expect(vetPage.getByText("Consultation marked as completed.").first()).toBeVisible();
  await expectStatus(page, id, "Completed");
});

// The owner books, and the vet opens the appointment in a second window.
async function bookInThreeDays(page: Page, browser: Browser) {
  const vetPage = await newWindow(browser, loginAsVet);
  const pet = `Luna ${runId()}`;
  await loginAsOwner(page);
  await addPet(page, pet);
  const day = new Date();
  day.setDate(day.getDate() + 3);
  await sendBooking(page, pet, `${toDateInput(day)}T10:00`);
  await expect(page.getByText("Consultation request sent.").first()).toBeVisible();
  const id = appointmentId(page);
  await vetPage.goto(`/Vet/Appointments/Details/${id}`);
  return { id, vetPage };
}

async function expectStatus(page: Page, id: string, status: string) {
  await page.goto(`/Owner/Appointments/Details/${id}`);
  await expect(page.locator(".page-head").getByText(status, { exact: true })).toBeVisible();
}

// Frees the time, so the next test can book it.
async function cancelAppointment(page: Page, id: string) {
  await page.goto(`/Owner/Appointments/Details/${id}`);
  await pressAndConfirm(page, page.getByRole("button", { name: "Cancel appointment" }), "Cancel appointment");
  await expect(page.getByText("Appointment cancelled.").first()).toBeVisible();
}

// Changes one appointment in the test database. It refuses any database that is not a UI test database.
function moveToYesterday(id: string) {
  const server = process.env.PETCARE_TEST_SQLSERVER ?? ".";
  const database = process.env.PETCARE_TEST_DB ?? "PetCare_UITest";
  if (!/uitest/i.test(database)) throw new Error("PETCARE_TEST_DB must be a UI test database.");
  execFileSync("sqlcmd", ["-S", server, "-E", "-d", database, "-b", "-Q",
    `SET QUOTED_IDENTIFIER ON; UPDATE Appointments SET ScheduledStartUtc = DATEADD(day, -4, ScheduledStartUtc) WHERE Id = ${Number(id)}`]);
}
