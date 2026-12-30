import { type Browser, expect, type Page } from "@playwright/test";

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
export async function addPerson(page: Page, role: string | RegExp) {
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

/** A new person with this role, already with a password of their own, on the page at this address. */
export async function openAs(browser: Browser, role: string | RegExp, address: string) {
	const administrator = await (await browser.newContext()).newPage();
	await administrator.goto("/accounts");
	await signIn(administrator);
	const person = await addPerson(administrator, role);
	await administrator.context().close();

	const page = await (await browser.newContext()).newPage();
	await page.goto(address);
	await signIn(page, person);
	await page.getByLabel("Current password").fill(person.password);
	await page.getByLabel("New password", { exact: true }).fill("my own long password");
	await page.getByLabel("Repeat new password").fill("my own long password");
	await page.getByRole("button", { name: "Change password" }).click();
	await expect(page.getByRole("heading", { name: "Choose your own password" })).toHaveCount(0);
	return page;
}
