import AxeBuilder from "@axe-core/playwright";
import { expect, type Page, test } from "@playwright/test";
import { signIn } from "./people";

const PHONE = { width: 360, height: 740 };

async function check(page: Page, name: string, ...without: string[]) {
	await page.evaluate(() => Promise.all(document.getAnimations().map((one) => one.finished)));
	// SCREENSHOTS=1 keeps pictures for a look at the design.
	if (process.env.SCREENSHOTS) {
		await page.screenshot({ path: `test-results/screens/${name}.png` });
	}
	const { violations } = await new AxeBuilder({ page }).disableRules(without).analyze();
	expect(violations.map(({ id, nodes }) => `${id}: ${nodes[0]?.html}`)).toEqual([]);
	const wider = await page.evaluate(
		() => document.documentElement.scrollWidth - document.documentElement.clientWidth,
	);
	expect(wider).toBe(0);
}

for (const [device, size] of [
	["computer", { width: 1280, height: 800 }],
	["phone", PHONE],
] as const) {
	test(`every page is accessible on a ${device}`, async ({ page }) => {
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

		await page.goto("/change-password");
		await expect(page.getByRole("heading", { name: "Change password" })).toBeVisible();
		await check(page, `${device}-password`);
	});
}

test("on a phone the menu opens over the page", async ({ page }) => {
	await page.setViewportSize(PHONE);
	await page.goto("/");
	await signIn(page);
	await page.getByRole("button", { name: "Open menu" }).click();
	await check(page, "phone-menu");
	await page.getByRole("dialog").getByRole("link", { name: "Accounts" }).click();
	await expect(page.getByRole("dialog")).toHaveCount(0);
	await expect(page.getByRole("heading", { name: "Accounts" })).toBeVisible();
});
