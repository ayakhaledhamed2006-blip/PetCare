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
    { name: "desktop", use: { ...devices["Desktop Chrome"] } },
    { name: "mobile", use: { ...devices["Pixel 7"] } },
  ],
});
