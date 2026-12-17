import { test, expect } from "@playwright/test";
import { loginAsOwner } from "./helpers";

for (const [name, url] of [["home", "/"], ["sign in", "/Account/Login"], ["my pets", "/Owner/Pets"]] as const) {
  test(`the ${name} page fits the screen without sideways scrolling`, async ({ page }, info) => {
    if (url.startsWith("/Owner")) await loginAsOwner(page);
    await page.goto(url);
    const tooWide = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    await page.screenshot({ path: `screenshots/${info.project.name}-${name.replace(" ", "-")}.png`, fullPage: false });
    expect(tooWide, `extra width in pixels`).toBeLessThanOrEqual(0);
  });
}
