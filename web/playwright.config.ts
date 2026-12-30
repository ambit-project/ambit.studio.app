import { defineConfig, devices } from "@playwright/test";

/** Against the whole system in containers: ./start.sh first. */
export default defineConfig({
	testDir: "e2e",
	fullyParallel: true,
	forbidOnly: !!process.env.CI,
	reporter: "list",
	timeout: 20_000,
	use: {
		baseURL: process.env.STUDIO_URL ?? "http://localhost:7510",
		actionTimeout: 5_000,
		trace: "retain-on-failure",
	},
	projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"] } }],
});
