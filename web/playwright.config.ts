import { defineConfig, devices } from "@playwright/test";

// In the logins of this run, so that only its accounts are blocked after it. Workers get it from here.
process.env.E2E_RUN ??= crypto.randomUUID().slice(0, 6);

/** Against the whole system in containers: ./start.sh first. */
export default defineConfig({
	testDir: "e2e",
	globalTeardown: "./e2e/blockAccounts.ts",
	fullyParallel: true,
	forbidOnly: !!process.env.CI,
	reporter: "list",
	timeout: 20_000,
	use: {
		baseURL: process.env.STUDIO_URL ?? "http://localhost:7510",
		// E2E_DARK=1 checks the contrast of the dark theme with the same tests.
		colorScheme: process.env.E2E_DARK ? "dark" : "light",
		actionTimeout: 5_000,
		trace: "retain-on-failure",
	},
	projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"] } }],
});
