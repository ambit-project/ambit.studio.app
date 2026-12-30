import { type Browser, expect, type Page } from "@playwright/test";
import { act, addProject, DELIVERY, winClient } from "./clients";
import { openAs } from "./people";

export const ACCOUNTANT = /^Accountant/;

/** A new client with finished work. Returns the name of the client. */
export async function finishWork(browser: Browser) {
	const client = await winClient(browser);
	const page = await openAs(browser, DELIVERY, "/projects");
	await addProject(page, client);
	const services = page.getByRole("region", { name: "Services" });
	await services.getByRole("button", { name: "New service" }).click();
	const form = page.getByRole("dialog", { name: "New service" });
	await form.getByLabel("Name").fill("Pages");
	await form.getByLabel("Net price").fill("1000");
	await form.getByRole("button", { name: "Add service" }).click();
	await act(page, "Pages", "Finish");
	await page.getByRole("alertdialog").getByRole("button", { name: "Finish" }).click();
	await expect(page.getByRole("list", { name: "Charges" })).toContainText("1,000 PLN");
	await page.context().close();
	return client;
}

/** The accountant sees the charge within seconds. */
export async function openCharges(browser: Browser, client: string) {
	const page = await openAs(browser, ACCOUNTANT, "/to-invoice");
	const region = page.getByRole("region", { name: client });
	await expect(async () => {
		await page.reload();
		await expect(region).toBeVisible({ timeout: 1500 });
	}).toPass({ timeout: 20_000 });
	return { page, region };
}

/** From the charges of the client to the draft made of them. */
export const openDraft = async (page: Page, client: string) => {
	await page.getByRole("button", { name: `Prepare draft for ${client}` }).click();
	await page.getByRole("link", { name: "Go to drafts" }).click();
	await page.getByRole("searchbox").fill(client.toLowerCase());
	const table = page.getByRole("table", { name: "Invoices" });
	await expect(table.getByRole("row")).toHaveCount(2);
	await table.getByRole("link", { name: "Draft" }).click();
	await expect(page.getByRole("heading", { name: "Draft", level: 1 })).toBeVisible();
};

/** Issues the open draft and returns its number. */
export async function issue(page: Page) {
	await page.getByRole("button", { name: "Issue", exact: true }).click();
	await page.getByRole("dialog").getByRole("button", { name: "Issue", exact: true }).click();
	await expect(page.getByText(/^Issued as /)).toBeVisible();
	return page.getByRole("heading", { level: 1 }).innerText();
}
