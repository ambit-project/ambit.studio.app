import { expect, type Page } from "@playwright/test";

/** From the page of a lead to its new draft. Returns the number. */
export async function addOffer(page: Page) {
	await page.getByRole("button", { name: "New offer" }).click();
	await page.getByRole("dialog").getByRole("button", { name: "Prepare draft" }).click();
	const heading = page.getByRole("heading", { name: /^OF-\d{4}-\d{4,}$/, level: 1 });
	await expect(heading).toBeVisible();
	return heading.innerText();
}

/** One piece, on the page of a draft. */
export async function addOfferLine(page: Page, description: string, price: string) {
	await page.getByRole("button", { name: "New line" }).click();
	const form = page.getByRole("dialog", { name: "New line" });
	await form.getByLabel("Description").fill(description);
	await form.getByLabel("Net price").fill(price);
	await form.getByRole("button", { name: "Add line" }).click();
	await expect(form).toHaveCount(0);
}
