import { expect, type Page } from "@playwright/test";

/** Leaves the person on the page of a new lead of a new company. */
export async function addLead(page: Page) {
	const company = `E2E ${crypto.randomUUID().slice(0, 13)}`;
	await page.goto("/companies");
	await page.getByRole("button", { name: "New company" }).click();
	await page.getByRole("dialog").getByLabel("Name").fill(company);
	await page.getByRole("button", { name: "Add company" }).click();
	await expect(page.getByRole("heading", { name: company, level: 1 })).toBeVisible();
	await page.getByRole("button", { name: "New lead" }).click();
	const form = page.getByRole("dialog", { name: "New lead" });
	await form.getByLabel("Title").fill("Cloud");
	await form.getByLabel("Net value").fill("500");
	await form.getByRole("button", { name: "Add lead" }).click();
	await expect(page.getByRole("heading", { name: "Cloud", level: 1 })).toBeVisible();
	return company;
}
