import { test, expect } from "@playwright/test";
import {
  accounts, loginAsAdmin, loginAsOwner, newWindow, openVetApplication, pressAndConfirm, runId, signUpOwner, signUpVet, submitLogin,
} from "./helpers";

// Journeys of the admin. The other user works in a second window.

test("the admin approves a new vet and the vet can sign in", async ({ page, browser }) => {
  test.slow();
  const vet = { ...accounts.vet, name: "Hana Samir", email: `hana.${runId()}@petcare.test` };
  const vetPage = await newWindow(browser, (p) => signUpVet(p, vet));
  await loginAsAdmin(page);
  await openVetApplication(page, vet.email);
  await pressAndConfirm(page, page.getByRole("button", { name: "Approve application" }), "Approve");
  await expect(page.getByText("Application approved.").first()).toBeVisible();
  await vetPage.context().clearCookies();
  expect(await submitLogin(vetPage, vet.email, vet.password)).toBe(true);
  await expect(vetPage).toHaveURL(/\/Vet\/Dashboard|\/Vet$/);
});

test("the admin rejects a vet and the vet sees the reason", async ({ page, browser }) => {
  test.slow();
  const vet = { ...accounts.vet, name: "Tarek Fathy", email: `tarek.${runId()}@petcare.test` };
  const vetPage = await newWindow(browser, (p) => signUpVet(p, vet));
  await loginAsAdmin(page);
  await openVetApplication(page, vet.email);
  await page.getByLabel("Reason for rejection").fill("The certificate is not readable");
  await pressAndConfirm(page, page.getByRole("button", { name: "Reject application" }), "Reject");
  await expect(page.getByText("Application rejected.").first()).toBeVisible();
  await vetPage.reload();
  await expect(vetPage.getByRole("heading", { name: "Your application was not approved" })).toBeVisible();
  await expect(vetPage.getByText("The certificate is not readable")).toBeVisible();
});

test("the admin reinstates a suspended user and the user can sign in again", async ({ page, browser }) => {
  test.slow();
  const email = `karim.${runId()}@petcare.test`;
  const userPage = await newWindow(browser);
  await signUpOwner(userPage, "Karim Test", email, "01022223333", accounts.owner.password);
  await expect(userPage).toHaveURL(/\/Owner/);

  await loginAsAdmin(page);
  await page.goto(`/Admin/Users?search=${encodeURIComponent(email)}`);
  await page.getByRole("button", { name: "Suspend", exact: true }).click();
  await page.getByLabel("Reason").fill("Test of the suspend button");
  await page.getByRole("button", { name: "Suspend account" }).click();
  await expect(page.getByText("Account suspended.").first()).toBeVisible();
  expect(await submitLogin(userPage, email, accounts.owner.password)).toBe(false);

  await page.goto(`/Admin/Users?search=${encodeURIComponent(email)}`);
  await page.getByRole("button", { name: "Reinstate" }).click();
  await expect(page.getByText("Account reinstated.").first()).toBeVisible();
  expect(await submitLogin(userPage, email, accounts.owner.password)).toBe(true);
});

test("the admin publishes an article, visitors read it, and the admin deletes it", async ({ page, browser }) => {
  test.slow();
  const title = `Summer care ${runId()}`;
  await loginAsAdmin(page);
  await page.goto("/Admin/Articles/Create");
  await page.getByLabel("Title").fill(title);
  await page.getByLabel("Summary").fill("How to keep your pet cool in summer.");
  await page.getByLabel("Content").fill("Give your pet fresh water and shade, and walk in the early morning.");
  await page.getByRole("button", { name: "Create article" }).click();
  await expect(page.getByText("Article created.").first()).toBeVisible();

  const visitor = await newWindow(browser);
  await visitor.goto("/Articles");
  await visitor.getByRole("link", { name: title }).first().click();
  await expect(visitor.getByRole("heading", { name: title })).toBeVisible();

  await page.goto(`/Admin/Articles?q=${encodeURIComponent(title)}`);
  await pressAndConfirm(page, page.getByRole("row").filter({ hasText: title }).getByRole("button", { name: "Delete" }), "Delete");
  await expect(page.getByText("Article deleted.").first()).toBeVisible();
});

test("the admin answers a support ticket and the owner reads the reply", async ({ page, browser }) => {
  test.slow();
  const subject = `Photo problem ${runId()}`;
  const ownerPage = await newWindow(browser, loginAsOwner);
  await ownerPage.goto("/Support/NewTicket");
  await ownerPage.getByLabel("Subject").fill(subject);
  await ownerPage.getByLabel("Description").fill("I cannot change the photo of my cat.");
  await ownerPage.getByRole("button", { name: "Send ticket" }).click();
  await expect(ownerPage.getByText("Support ticket created.").first()).toBeVisible();

  await loginAsAdmin(page);
  await page.goto("/Admin/Tickets");
  await page.getByRole("row").filter({ hasText: subject }).getByRole("link").click();
  await page.getByLabel("Reply to the user").fill("Please use a JPG photo smaller than 5 MB.");
  await page.getByRole("button", { name: /reply/i }).click();
  await expect(page.getByText("Reply sent.").first()).toBeVisible();

  await ownerPage.goto("/Support");
  await ownerPage.getByRole("link", { name: subject }).click();
  await expect(ownerPage.getByText("Please use a JPG photo smaller than 5 MB.")).toBeVisible();
});

test("the admin sends an announcement and the owner receives it", async ({ page, browser }) => {
  test.slow();
  const title = `Clinic day ${runId()}`;
  await loginAsAdmin(page);
  await page.goto("/Admin/Announcements");
  await page.getByLabel("Title").fill(title);
  await page.getByLabel("Message").fill("Free checkups on Friday.");
  await page.getByRole("button", { name: "Send announcement" }).click();
  await expect(page.getByText("Announcement sent to the selected users.").first()).toBeVisible();

  const ownerPage = await newWindow(browser, loginAsOwner);
  await ownerPage.goto("/Notifications");
  await expect(ownerPage.getByRole("main").getByText(title).first()).toBeVisible();

  // Remove the banner, so it does not stay on the pages of the next tests.
  await pressAndConfirm(page, page.getByRole("listitem").filter({ hasText: title }).getByRole("button", { name: "Remove" }), "Remove");
  await expect(page.getByText("Announcement removed.").first()).toBeVisible();
});
