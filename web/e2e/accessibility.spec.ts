import { expect, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { signIn } from "./people";

for (const [device, size] of DEVICES) {
	test(`every page is accessible on a ${device}`, async ({ page }) => {
		// The list of accounts is long after many runs, and all of it is checked.
		test.setTimeout(60_000);
		await page.setViewportSize(size);
		await page.goto("/sign-in");
		await expect(page.getByRole("heading", { name: "Sign in" })).toBeVisible();
		await check(page, `${device}-sign-in`);
		await signIn(page);
		await expect(page.getByRole("heading", { name: /^Hello/ })).toBeVisible();
		await check(page, `${device}-home`);

		await page.goto("/accounts");
		await expect(page.getByRole("button", { name: /^Actions for/ }).first()).toBeVisible();
		await check(page, `${device}-accounts`);
		await page
			.getByRole("button", { name: /^Actions for/ })
			.first()
			.click();
		// An open menu is outside of the regions of the page, and has the focus.
		await check(page, `${device}-actions`, "region");
		await page.getByRole("menuitem", { name: "Change" }).click();
		await expect(page.getByRole("dialog")).toBeVisible();
		await check(page, `${device}-change`);

		await page.goto("/background-tasks");
		await expect(page.getByText("Draw an offer as PDF").first()).toBeAttached();
		await expect(page.getByText("Loading")).toHaveCount(0);
		await check(page, `${device}-background-tasks`);

		await page.goto("/change-password");
		await expect(page.getByRole("heading", { name: "Change password" })).toBeVisible();
		await check(page, `${device}-password`);
	});
}

test("on a phone the menu opens over the page", async ({ page }) => {
	await page.setViewportSize({ width: 360, height: 740 });
	await page.goto("/");
	await signIn(page);
	await page.getByRole("button", { name: "Open menu" }).click();
	await check(page, "phone-menu");
	await page.getByRole("dialog").getByRole("link", { name: "Accounts" }).click();
	await expect(page.getByRole("dialog")).toHaveCount(0);
	await expect(page.getByRole("heading", { name: "Accounts" })).toBeVisible();
});
