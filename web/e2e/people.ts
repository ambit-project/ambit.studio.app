import { expect, type Page } from "@playwright/test";

/** As in infrastructure/.env.example. */
const ADMINISTRATOR = {
	login: process.env.ADMIN_LOGIN ?? "admin",
	password: process.env.ADMIN_PASSWORD ?? "local-administrator",
};

export async function signIn(page: Page, { login, password } = ADMINISTRATOR) {
	await page.getByLabel("Login").fill(login);
	await page.getByLabel("Password").fill(password);
	await page.getByRole("button", { name: "Sign in" }).click();
}

/** Returns the login and the temporary password. The administrator is on the page with accounts. */
export async function addPerson(page: Page, role: string) {
	const login = `e2e-${crypto.randomUUID().slice(0, 13)}`;
	await page.getByRole("button", { name: "New account" }).click();
	const form = page.getByRole("dialog", { name: "New account" });
	await form.getByLabel("Name").fill(`Person ${login}`);
	await form.getByLabel("Login").fill(login);
	await form.getByRole("checkbox", { name: role }).check();
	await form.getByRole("button", { name: "Create account" }).click();
	const shown = page.getByRole("dialog", { name: "Temporary password" });
	const password = await shown.getByRole("code").innerText();
	await shown.getByRole("button", { name: "Done" }).click();
	await expect(page.getByRole("row", { name: login })).toBeVisible();
	return { login, password };
}
