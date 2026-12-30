import AxeBuilder from "@axe-core/playwright";
import { expect, type Page } from "@playwright/test";

export const DEVICES = [
	["computer", { width: 1280, height: 800 }],
	["phone", { width: 360, height: 740 }],
] as const;

/** No violations of accessibility, and nothing sticks out of the screen. */
export async function check(page: Page, name: string, ...without: string[]) {
	// Settled, because the animation of loading is cancelled when the data comes.
	await page.evaluate(async () => {
		await Promise.allSettled(document.getAnimations().map((one) => one.finished));
	});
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
