import { type Browser, expect, type Page } from "@playwright/test";
import { openAs } from "./people";

/** A name that no other run has used. */
export const unique = () => `E2E ${crypto.randomUUID().slice(0, 13)}`;

export const DELIVERY = /^Delivery/;

/** Sales wins a lead of a new company, which makes it a client. Returns its name. */
export async function winClient(browser: Browser) {
	const page = await openAs(browser, "Sales manager", "/companies");
	const name = unique();
	await page.getByRole("button", { name: "New company" }).click();
	await page.getByRole("dialog").getByLabel("Name").fill(name);
	await page.getByRole("button", { name: "Add company" }).click();
	await page.getByRole("button", { name: "New lead" }).click();
	const form = page.getByRole("dialog", { name: "New lead" });
	await form.getByLabel("Title").fill("Shop");
	await form.getByLabel("Net value").fill("5000");
	await form.getByRole("button", { name: "Add lead" }).click();
	await page.getByRole("button", { name: "Won" }).click();
	await page.getByRole("alertdialog").getByRole("button", { name: "Won" }).click();
	await expect(page.getByText("It will appear in projects shortly.")).toBeVisible();
	await page.context().close();
	return name;
}

/** Leaves the person on the page of the new project. */
export async function addProject(page: Page, client: string) {
	const name = unique();
	await page.getByRole("button", { name: "New project" }).click();
	const form = page.getByRole("dialog", { name: "New project" });
	const choice = form.getByRole("combobox", { name: "Client" });
	// The copy of the client comes within seconds.
	await expect(async () => {
		await choice.fill("");
		await choice.fill(client);
		await expect(page.getByRole("option", { name: client })).toBeVisible({ timeout: 1500 });
	}).toPass({ timeout: 20_000 });
	await page.getByRole("option", { name: client }).click();
	await form.getByLabel("Name").fill(name);
	await form.getByLabel("Starts", { exact: true }).fill("1.2.2027");
	await form.getByLabel("Ends", { exact: true }).fill("1.1.2027");
	await form.getByRole("button", { name: "Add project" }).click();
	await expect(form.getByText("The end cannot be before the start.")).toBeVisible();
	await form.getByLabel("Ends", { exact: true }).fill("30.6.2099");
	await form.getByRole("button", { name: "Add project" }).click();
	await expect(page.getByRole("heading", { name, level: 1 })).toBeVisible();
	return name;
}

/** Chooses an action from the menu of a row. */
export const act = async (page: Page, service: string, action: string) => {
	await page.getByRole("button", { name: `Actions for ${service}` }).click();
	await page.getByRole("menuitem", { name: action, exact: true }).click();
};
