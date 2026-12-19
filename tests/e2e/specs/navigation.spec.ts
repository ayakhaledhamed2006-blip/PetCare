import { test, expect } from "@playwright/test";
import { hrefsIn, loginAsAdmin, loginAsOwner, loginAsVet, openMenuIfFolded } from "./helpers";

test("the home page shows the site name and its main heading", async ({ page }) => {
  await page.goto("/");
  await expect(page).toHaveTitle(/PetCare/);
  await expect(page.getByRole("heading", { level: 1 })).toBeVisible();
});

test("every link in the public navigation bar and footer opens a page (no 404)", async ({ page }) => {
  await page.goto("/");
  const hrefs = [
    ...(await hrefsIn(page, page.getByRole("navigation", { name: "Main" }))),
    ...(await hrefsIn(page, page.getByRole("contentinfo"))),
  ];
  expect(hrefs.length).toBeGreaterThan(3);
  for (const href of new Set(hrefs)) {
    const response = await page.request.get(href);
    expect(response.status(), `link ${href}`).toBe(200);
  }
});

test("every link in the pet owner menu opens a page (no 404)", async ({ page }) => {
  await loginAsOwner(page);
  const hrefs = await hrefsIn(page, page.getByRole("navigation", { name: "Main navigation" }));
  expect(hrefs.length).toBeGreaterThan(5);
  for (const href of hrefs) {
    const response = await page.request.get(href);
    expect(response.status(), `link ${href}`).toBe(200);
  }
});

test("every link in the admin menu opens a page (no 404)", async ({ page }) => {
  await loginAsAdmin(page);
  const hrefs = await hrefsIn(page, page.getByRole("navigation", { name: "Main navigation" }));
  expect(hrefs.length).toBeGreaterThan(5);
  for (const href of hrefs) {
    const response = await page.request.get(href);
    expect(response.status(), `link ${href}`).toBe(200);
  }
});

test("every link in the vet menu opens a page (no 404)", async ({ page }) => {
  test.slow(); // the first run also creates and approves the vet account
  await loginAsVet(page);
  const hrefs = await hrefsIn(page, page.getByRole("navigation", { name: "Main navigation" }));
  expect(hrefs).toEqual(expect.arrayContaining(["/Vet/Appointments", "/Vet/Patients", "/Vet/Profile"]));
  for (const href of hrefs) {
    const response = await page.request.get(href);
    expect(response.status(), `link ${href}`).toBe(200);
  }
});

test("the sign in and sign up pages show the site menu (retest of BUG-006)", async ({ page }) => {
  for (const url of ["/Account/Login", "/Account/RegisterOwner"]) {
    await page.goto(url);
    const menu = page.getByRole("navigation", { name: "Site" });
    await expect(menu.getByRole("link", { name: "Home" }), `page ${url}`).toBeVisible();
    await menu.getByRole("link", { name: "Care tips" }).click();
    await expect(page).toHaveURL(/\/Articles/);
  }
});

test("the Care tips link opens the care tips page", async ({ page }) => {
  await page.goto("/");
  await openMenuIfFolded(page);
  await page.getByRole("navigation", { name: "Main" }).getByRole("link", { name: "Care tips" }).click();
  await expect(page).toHaveURL(/\/Articles/);
  await expect(page.getByRole("heading", { name: "Pet care tips" })).toBeVisible();
});

test("the My pets link in the owner menu opens the list of pets", async ({ page }) => {
  await loginAsOwner(page);
  await openMenuIfFolded(page);
  await page.getByRole("link", { name: "My pets" }).first().click();
  await expect(page).toHaveURL(/\/Owner\/Pets/);
  await expect(page.getByRole("heading", { name: "My pets", level: 1 })).toBeVisible();
});

test("private pages send a visitor to the sign-in page", async ({ page }) => {
  const privatePages = [
    "/Owner", "/Owner/Pets", "/Owner/Reminders", "/Owner/Appointments", "/Owner/Appointments/Vets", "/Owner/Guide", "/Owner/Guide/Quiz",
    "/Vet", "/Vet/Appointments", "/Vet/Patients", "/Vet/Profile",
    "/Admin", "/Admin/Vets", "/Admin/Users", "/Admin/Articles", "/Admin/Announcements", "/Admin/Complaints", "/Admin/Tickets", "/Admin/Settings", "/Admin/Audit",
    "/Support", "/Chat", "/Notifications", "/Account/Profile",
  ];
  for (const url of privatePages) {
    await page.goto(url);
    await expect(page, `page ${url}`).toHaveURL(/\/Account\/Login/);
  }
});

test("a pet owner cannot open an admin page", async ({ page }) => {
  await loginAsOwner(page);
  await page.goto("/Admin/Users");
  await expect(page.getByRole("heading", { name: "You do not have access to this page" })).toBeVisible();
});

test("sign out ends the session", async ({ page }) => {
  await loginAsOwner(page);
  await openMenuIfFolded(page);
  await page.getByRole("button", { name: "Sign out" }).first().click();
  await page.goto("/Owner/Pets");
  await expect(page).toHaveURL(/\/Account\/Login/);
});
