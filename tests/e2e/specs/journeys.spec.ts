import { test, expect } from "@playwright/test";
import { accounts, loginAsOwner, runId, signUpOwner, submitLogin } from "./helpers";

test("a new pet owner signs up and sees the dashboard", async ({ page }) => {
  const id = runId();
  await signUpOwner(page, "Mona Ali", `mona.${id}@petcare.test`, "01022223333", accounts.owner.password);
  await expect(page).toHaveURL(/\/Owner/);
  await expect(page.getByRole("heading", { name: "Hello, Mona" })).toBeVisible();
});

test("a pet owner adds a pet and sees its page", async ({ page }) => {
  const name = `Luna ${runId()}`;
  await loginAsOwner(page);
  await page.goto("/Owner/Pets/Create");
  await page.getByLabel("Name").fill(name);
  await page.getByLabel("Type").selectOption("Cat");
  await page.getByLabel("Breed").fill("Persian");
  await page.getByLabel("Gender").selectOption("Female");
  await page.getByLabel("Date of birth").fill("2023-05-10");
  await page.getByRole("button", { name: "Add pet" }).click();
  await expect(page).toHaveURL(/\/Owner\/Pets\/Details/);
  await expect(page.getByRole("heading", { name, level: 1 })).toBeVisible();
});

test("a pet owner creates a reminder and sees it in the list", async ({ page }) => {
  const title = `Rabies vaccine ${runId()}`;
  await loginAsOwner(page);
  await page.goto("/Owner/Pets/Create");
  await page.getByLabel("Name").fill(`Max ${runId()}`);
  await page.getByLabel("Type").selectOption("Dog");
  await page.getByLabel("Breed").fill("Baladi");
  await page.getByRole("button", { name: "Add pet" }).click();
  await page.goto("/Owner/Reminders/Create");
  await page.getByLabel("Pet").selectOption({ index: 1 });
  await page.getByLabel("Title").fill(title);
  await page.getByLabel(/Due date/).fill("2027-01-15T09:00");
  await page.getByRole("button", { name: "Create reminder" }).click();
  await expect(page).toHaveURL(/\/Owner\/Reminders/);
  await expect(page.getByText(title)).toBeVisible();
});

test("a wrong password shows an error and stays on the sign-in page", async ({ page }) => {
  await submitLogin(page, accounts.owner.email, "Wrong-password-1");
  await expect(page.getByText("Incorrect email or password.")).toBeVisible();
  await expect(page).toHaveURL(/\/Account\/Login/);
});

test("the site refuses a pet born more than 40 years ago", async ({ page }) => {
  await loginAsOwner(page);
  await page.goto("/Owner/Pets/Create");
  await page.getByLabel("Name").fill("Old cat");
  await page.getByLabel("Type").selectOption("Cat");
  await page.getByLabel("Breed").fill("Persian");
  // The date picker blocks old dates; send the form the way a script would.
  await page.getByLabel("Date of birth").evaluate((el) => el.removeAttribute("min"));
  await page.getByLabel("Date of birth").fill("1800-01-01");
  await page.getByRole("button", { name: "Add pet" }).click();
  await expect(page.getByText("The date of birth cannot be more than 40 years ago.")).toBeVisible();
  await expect(page).toHaveURL(/\/Owner\/Pets\/Create/);
});

test("sign up refuses the phone number 123", async ({ page }) => {
  await signUpOwner(page, "Short Phone", `phone.${runId()}@petcare.test`, "123", accounts.owner.password);
  await expect(page).toHaveURL(/\/Account\/RegisterOwner/);
  await expect(page.getByText(/valid phone number/i)).toBeVisible();
});

test("sign in with empty fields shows what is missing", async ({ page }) => {
  await page.goto("/Account/Login");
  await page.getByRole("button", { name: "Sign in" }).click();
  await expect(page).toHaveURL(/\/Account\/Login/);
  await expect(page.getByText(/email.*required|enter your email/i)).toBeVisible();
});
