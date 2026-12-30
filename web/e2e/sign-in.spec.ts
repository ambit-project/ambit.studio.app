import { expect, test } from "@playwright/test";
import { signIn } from "./people";

test("signing in returns to the page that was asked for, and signing out leaves nothing", async ({
	page,
}) => {
	await page.goto("/accounts?status=active");
	await expect(page).toHaveTitle("Sign in – Studio");
	await signIn(page);
	await expect(page).toHaveURL("/accounts?status=active");
	await page.getByRole("link", { name: "Home" }).click();
	await expect(page.getByRole("heading", { name: /^Hello/ })).toBeVisible();

	await page.getByRole("button", { name: "your account" }).click();
	await page.getByRole("menuitem", { name: "Sign out" }).click();
	await expect(page.getByRole("heading", { name: "Sign in" })).toBeVisible();
	await page.goBack();
	await expect(page.getByRole("heading", { name: "Sign in" })).toBeVisible();
});

test("a wrong password clears only the password", async ({ page }) => {
	await page.goto("/sign-in");
	await signIn(page, { login: `nobody-${crypto.randomUUID()}`, password: "wrong" });

	await expect(page.getByRole("alert")).toBeVisible();
	await expect(page.getByLabel("Login")).toHaveValue(/^nobody/);
	await expect(page.getByLabel("Password")).toHaveValue("");
	await expect(page.getByLabel("Password")).toBeFocused();
});

test("for a demonstration the page is already filled", async ({ page }) => {
	const { WEB_LOGIN = "admin", APP_PASSWORD = "app512", WEB_PASSWORD = APP_PASSWORD } = process.env;
	await page.goto("/sign-in");
	await expect(page.getByLabel("Login")).toHaveValue(WEB_LOGIN);
	await expect(page.getByLabel("Password")).toHaveValue(WEB_PASSWORD);
});

test("a session that ended while the page was open leads back to it", async ({ page, context }) => {
	await page.goto("/accounts");
	await signIn(page);
	await expect(page.getByRole("heading", { name: "Accounts" })).toBeVisible();
	await context.clearCookies();

	await page.getByRole("button", { name: "New account" }).click();
	await page.getByRole("button", { name: "Create account" }).click();

	await expect(page.getByText("Your session has ended.")).toBeVisible();
	await signIn(page);
	await expect(page).toHaveURL("/accounts");
});

test("a link cannot lead to a foreign page", async ({ page }) => {
	await page.goto("/sign-in?redirect=//evil.example");
	await signIn(page);
	await expect(page.getByRole("heading", { name: /^Hello/ })).toBeVisible();
	await expect(page).toHaveURL("/");
});
