import { expect, test } from "@playwright/test";
import { check, DEVICES } from "./check";

// They are there after ./start.sh --seed.
test("each sample person signs in with one click", async ({ page }) => {
	await page.goto("/sign-in");
	await page.getByRole("link", { name: "Choose a sample person instead" }).click();
	const people = page.getByRole("main").getByRole("listitem");
	await expect(people).toHaveCount(10);
	for (let i = 0; i < 10; i++) {
		const [name = ""] = (await people.nth(i).innerText()).split("\n");
		await people.nth(i).getByRole("button").click();
		await expect(page.getByRole("heading", { name: `Hello, ${name}` })).toBeVisible();
		await page.getByRole("button", { name: "your account" }).click();
		await page.getByRole("menuitem", { name: "Switch person" }).click();
		await expect(people).toHaveCount(10);
	}
});

test("a refusal says what to do", async ({ page }) => {
	await page.route("**/api/**", (route) =>
		route.request().method() === "POST"
			? route.fulfill({ status: 401, json: { detail: "Wrong login or password." } })
			: route.continue(),
	);
	await page.goto("/quicklogin");
	await page.getByRole("button", { name: /Ewa Lis/ }).click();
	await expect(page.getByRole("alert")).toContainText("./start.sh --seed");
	await expect(page).toHaveURL("/quicklogin");
});

test("the choice of a person is accessible", async ({ page }) => {
	for (const [device, size] of DEVICES) {
		await page.setViewportSize(size);
		await page.goto("/quicklogin");
		await expect(page.getByRole("heading", { name: "Choose who you are" })).toBeVisible();
		await check(page, `${device}-quicklogin`);
	}
});
