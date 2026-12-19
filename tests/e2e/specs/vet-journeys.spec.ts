import { test, expect, Browser, Page } from "@playwright/test";
import {
  accounts, addPet, bookAppointment, loginAsOwner, loginAsVet, newWindow, runId, signUpVet,
} from "./helpers";

// Journeys of a veterinarian. The owner works in a second window.

test("a vet approves a request and the owner sees it approved", async ({ page, browser }) => {
  test.slow();
  const { ownerPage } = await openNewRequest(page, browser);
  await page.getByRole("button", { name: "Approve appointment" }).click();
  await expect(page.getByText("Appointment approved.").first()).toBeVisible();
  await ownerPage.reload();
  await expect(ownerPage.locator(".page-head").getByText("Approved", { exact: true })).toBeVisible();
  await expect(ownerPage.getByRole("link", { name: "Open chat with the vet" })).toBeVisible();
});

test("a vet declines a request and the owner sees the reason", async ({ page, browser }) => {
  test.slow();
  const { ownerPage } = await openNewRequest(page, browser);
  await page.getByLabel("Reason (optional)").fill("I am away on that day");
  await page.getByRole("button", { name: "Decline" }).click();
  await page.getByRole("dialog").getByRole("button", { name: "Decline", exact: true }).click();
  await expect(page.getByText("Request declined.").first()).toBeVisible();
  await ownerPage.reload();
  await expect(ownerPage.locator(".page-head").getByText("Rejected", { exact: true })).toBeVisible();
  await expect(ownerPage.getByText("I am away on that day", { exact: true })).toBeVisible();
});

test("a vet adds a medical record and the owner sees it", async ({ page, browser }) => {
  test.slow();
  const { ownerPage, pet } = await openNewRequest(page, browser);
  await page.getByRole("button", { name: "Approve appointment" }).click();
  await expect(page.getByText("Appointment approved.").first()).toBeVisible();
  await page.getByRole("link", { name: "Add record" }).click();
  await page.getByLabel("Title").fill("Rabies vaccine first dose");
  await page.getByRole("button", { name: "Add record" }).click();
  await expect(page.getByText("Medical record added. The owner was notified.").first()).toBeVisible();
  await ownerPage.getByRole("main").getByRole("link", { name: pet, exact: true }).click();
  await expect(ownerPage.getByText("Rabies vaccine first dose").first()).toBeVisible();
});

test("a vet edits the profile and owners see the new clinic", async ({ page, browser }) => {
  test.slow();
  const clinic = `Happy Paws ${runId()}`;
  await loginAsVet(page);
  await page.goto("/Vet/Profile/Edit");
  await page.getByLabel("Clinic name").fill(clinic);
  await page.getByRole("button", { name: "Save changes" }).click();
  await expect(page.getByText("Profile updated.").first()).toBeVisible();
  const ownerPage = await newWindow(browser, loginAsOwner);
  await ownerPage.goto(`/Owner/Appointments/Vets?search=${encodeURIComponent(clinic)}`);
  await expect(ownerPage.getByRole("heading", { name: `Dr. ${accounts.vet.name}` })).toBeVisible();
});

test("a new vet waits for approval and cannot open the vet pages", async ({ page }) => {
  await signUpVet(page, { ...accounts.vet, name: "Nour Adel", email: `nour.${runId()}@petcare.test` });
  await page.goto("/Vet/Appointments");
  await expect(page.getByRole("heading", { name: "You do not have access to this page" })).toBeVisible();
});

// The owner adds a pet and books; then the vet opens the request.
async function openNewRequest(page: Page, browser: Browser) {
  const pet = `Oscar ${runId()}`;
  const ownerPage = await newWindow(browser, loginAsOwner);
  await addPet(ownerPage, pet);
  const id = await bookAppointment(ownerPage, pet);
  await loginAsVet(page);
  await page.goto(`/Vet/Appointments/Details/${id}`);
  return { ownerPage, pet };
}
