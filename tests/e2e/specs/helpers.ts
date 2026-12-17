import { expect, Page } from "@playwright/test";
import * as fs from "fs";
import * as path from "path";

// Test accounts of the test database (not in git; see test-accounts.example.json).
export const accounts = JSON.parse(
  fs.readFileSync(path.join(__dirname, "..", "test-accounts.json"), "utf8"));

// Fills and sends the real sign-in form.
export async function submitLogin(page: Page, email: string, password: string) {
  await page.goto("/Account/Login");
  await page.getByLabel("Email").fill(email);
  await page.getByLabel("Password", { exact: true }).fill(password);
  await page.getByRole("button", { name: "Sign in" }).click();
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
  await submitLogin(page, o.email, o.password);
  if (page.url().includes("/Account/Login")) {
    await signUpOwner(page, o.name, o.email, o.phone, o.password);
  }
  await expect(page).toHaveURL(/\/Owner\/Dashboard|\/Owner$/);
}

export async function loginAsAdmin(page: Page) {
  await submitLogin(page, accounts.admin.email, accounts.admin.password);
  await expect(page).toHaveURL(/\/Admin/);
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
