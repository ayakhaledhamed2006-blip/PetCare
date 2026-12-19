import { test, expect } from "@playwright/test";
import {
  addPet, bookAppointment, loginAsOwner, loginAsVet, newWindow, pressAndConfirm, randomSlot, runId, sendBooking, toDateInput,
} from "./helpers";

// Journeys of a pet owner: pets, reminders and appointments.

test("a pet owner edits a pet and sees the new name", async ({ page }) => {
  const id = runId();
  await loginAsOwner(page);
  await addPet(page, `Rocky ${id}`);
  await page.getByRole("main").getByRole("link", { name: /Edit$/ }).click();
  await page.getByLabel("Name").fill(`Simba ${id}`);
  await page.getByRole("button", { name: "Save changes" }).click();
  await expect(page.getByText("Pet profile updated successfully!").first()).toBeVisible();
  await expect(page.getByRole("heading", { name: `Simba ${id}`, level: 1 })).toBeVisible();
});

test("a pet owner deletes a pet and it leaves the list", async ({ page }) => {
  const name = `Bella ${runId()}`;
  await loginAsOwner(page);
  await addPet(page, name);
  await pressAndConfirm(page, page.getByRole("button", { name: "Delete" }), "Delete pet");
  await expect(page.getByText("Pet deleted successfully.").first()).toBeVisible();
  await page.goto(`/Owner/Pets?search=${encodeURIComponent(name)}`);
  await expect(page.getByRole("heading", { name, exact: true })).toHaveCount(0);
});

test("a pet owner marks a reminder as done", async ({ page }) => {
  const id = runId();
  const due = new Date();
  due.setDate(due.getDate() + 30);
  await loginAsOwner(page);
  await addPet(page, `Max ${id}`);
  await page.goto("/Owner/Reminders/Create");
  await page.getByLabel("Pet", { exact: true }).selectOption({ label: `Max ${id}` });
  await page.getByLabel("Title").fill(`Grooming ${id}`);
  await page.getByLabel(/Due date/).fill(`${toDateInput(due)}T09:00`);
  await page.getByRole("button", { name: "Create reminder" }).click();
  const row = page.getByRole("row").filter({ hasText: `Grooming ${id}` });
  await row.getByRole("button", { name: "Done" }).click();
  await expect(page.getByText("Marked as done.").first()).toBeVisible();
  await page.goto("/Owner/Reminders?status=Completed");
  await expect(page.getByText(`Grooming ${id}`)).toBeVisible();
});

test("a pet owner books an appointment and sees it in the list", async ({ page }) => {
  const pet = `Luna ${runId()}`;
  await loginAsOwner(page);
  await addPet(page, pet);
  await bookAppointment(page, pet);
  await expect(page.locator(".page-head").getByText("Requested", { exact: true })).toBeVisible();
  await page.goto("/Owner/Appointments");
  await expect(page.getByRole("link", { name: `${pet} with Dr.` })).toBeVisible();
});

test("a pet owner changes an appointment by accepting a new time from the vet", async ({ page, browser }) => {
  test.slow();
  const pet = `Milo ${runId()}`;
  await loginAsOwner(page);
  await addPet(page, pet);
  const id = await bookAppointment(page, pet);

  const vetPage = await newWindow(browser, loginAsVet);
  let newTime = "";
  await expect(async () => { // another time if this one is taken
    newTime = randomSlot();
    await vetPage.goto(`/Vet/Appointments/Details/${id}`);
    await vetPage.getByLabel("Propose another time").fill(newTime);
    await vetPage.getByRole("button", { name: "Send new time" }).click();
    await expect(vetPage.getByText("New time proposed to the owner.").first()).toBeVisible({ timeout: 3000 });
  }).toPass();

  await page.reload();
  await page.getByRole("button", { name: "Accept" }).click();
  await expect(page.getByText("New time accepted.").first()).toBeVisible();
  await expect(page.locator(".page-head").getByText("Approved", { exact: true })).toBeVisible();
  const [year, , rest] = newTime.split("-");
  await expect(page.locator(".page-head")).toContainText(`${rest.slice(0, 2)} `);
  await expect(page.locator(".page-head")).toContainText(`${year}, ${rest.slice(3)}`);
});

test("a pet owner cancels an appointment", async ({ page }) => {
  const pet = `Coco ${runId()}`;
  await loginAsOwner(page);
  await addPet(page, pet);
  await bookAppointment(page, pet);
  await pressAndConfirm(page, page.getByRole("button", { name: "Cancel appointment" }), "Cancel appointment");
  await expect(page.getByText("Appointment cancelled.").first()).toBeVisible();
  await expect(page.locator(".page-head").getByText("Cancelled", { exact: true })).toBeVisible();
});

test("the site refuses an appointment in the past", async ({ page }) => {
  const pet = `Nemo ${runId()}`;
  const yesterday = new Date();
  yesterday.setDate(yesterday.getDate() - 1);
  await loginAsOwner(page);
  await addPet(page, pet);
  await sendBooking(page, pet, `${toDateInput(yesterday)}T10:00`);
  await expect(page.getByText(/Appointments must be booked at least/)).toBeVisible();
  await expect(page).toHaveURL(/\/Owner\/Appointments\/Book/);
});
