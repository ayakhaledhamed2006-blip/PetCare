import { defineConfig, devices } from "@playwright/test";

// Run against a copy of PetCare that uses a separate test database.
export default defineConfig({
  testDir: "./specs",
  workers: 1,
  reporter: [["list"]],
  use: {
    baseURL: process.env.PETCARE_URL ?? "http://localhost:5199",
    screenshot: "only-on-failure",
  },
  projects: [
    // Phase 6: navigation, journeys and screen size, on two screens.
    { name: "desktop", testIgnore: /phase3/, use: { ...devices["Desktop Chrome"] } },
    { name: "mobile", testIgnore: /phase3/, use: { ...devices["Pixel 7"] } },
    // Phase 3: the manual black box test cases, on the desktop as we ran them by hand.
    { name: "phase3", testMatch: /phase3/, use: { ...devices["Desktop Chrome"] } },
  ],
});
