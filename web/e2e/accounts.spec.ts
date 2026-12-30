import { expect, test } from "@playwright/test";
import { addPerson, signIn } from "./people";

test("a new person signs in, chooses a password and is signed out when blocked", async ({
	page,
	browser,
}) => {
	await page.goto("/accounts");
	await signIn(page);
	await expect(page.getByRole("heading", { name: "Accounts" })).toBeVisible();
	const person = await addPerson(page, "Delivery");

	const other = await (await browser.newContext()).newPage();
	await other.goto("/");
	await signIn(other, person);
	await expect(other.getByRole("heading", { name: "Choose your own password" })).toBeVisible();
	await other.getByLabel("Current password").fill(person.password);
	await other.getByLabel("New password", { exact: true }).fill("short");
	await other.getByLabel("Repeat new password").fill("short");
	await other.getByRole("button", { name: "Change password" }).click();
	await expect(other.getByLabel("New password", { exact: true })).toHaveAttribute("aria-invalid");
	await other.getByLabel("New password", { exact: true }).fill("my own long password");
	await other.getByLabel("Repeat new password").fill("my own long password");
	await other.getByRole("button", { name: "Change password" }).click();
	await expect(other.getByRole("heading", { name: /^Hello/ })).toBeVisible();

	// The menu shows every page, and the page says what is missing.
	await other.getByRole("link", { name: "Accounts no access" }).click();
	await expect(other.getByText("You have no access to this page")).toBeVisible();
	await expect(other.getByRole("main")).toContainText("accounts.manage");
	await expect(other.getByRole("main")).toContainText("Administrator");

	await page.reload();
	await page.getByRole("button", { name: `Actions for Person ${person.login}` }).click();
	await page.getByRole("menuitem", { name: "Block" }).click();
	await page.getByRole("button", { name: "Block", exact: true }).click();
	await expect(page.getByRole("row", { name: person.login })).toContainText("Blocked");

	await other.goto("/");
	await expect(other.getByRole("heading", { name: "Sign in" })).toBeVisible();
});

test("a taken login is explained at its field", async ({ page }) => {
	await page.goto("/accounts");
	await signIn(page);
	await page.getByRole("button", { name: "New account" }).click();
	const form = page.getByRole("dialog", { name: "New account" });
	await form.getByLabel("Name").fill("Somebody");
	await form.getByLabel("Login").fill("admin");
	await form.getByRole("checkbox", { name: "Delivery" }).check();
	await form.getByRole("button", { name: "Create account" }).click();

	await expect(form.getByLabel("Login")).toHaveAccessibleDescription(
		"This login is already taken.",
	);
	await expect(form.getByLabel("Login")).toBeFocused();
	// Typed text is not lost without a question.
	await page.keyboard.press("Escape");
	await expect(page.getByRole("alertdialog")).toContainText("What you have typed will be lost.");
});

test("a changed account shows the new role", async ({ page }) => {
	await page.goto("/accounts");
	await signIn(page);
	const person = await addPerson(page, "Delivery");
	await page.getByLabel("Search by name or login").fill(person.login);
	await page.getByRole("button", { name: /^Actions for/ }).click();
	await page.getByRole("menuitem", { name: "Change" }).click();
	await page.getByRole("dialog").getByRole("checkbox", { name: "Sales manager" }).check();
	await page.getByRole("button", { name: "Save" }).click();

	await expect(page.getByRole("dialog")).toHaveCount(0);
	await expect(page.getByRole("row", { name: person.login })).toContainText(
		"Sales manager, Delivery",
	);
});
