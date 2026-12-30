import { expect, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { addLead } from "./newLead";
import { openAs } from "./people";

test("a number of the report is as long as the list behind it", async ({ browser }) => {
	const page = await openAs(browser, "Sales manager", "/sales-activity");
	await expect(page.getByRole("status").filter({ hasText: "so far" })).toBeVisible();
	await expect(page.getByRole("button", { name: "Next week" })).toBeDisabled();
	await page.getByRole("button", { name: "Month", exact: true }).click();
	await page.getByRole("button", { name: "Previous month" }).click();
	await expect(page).toHaveURL(/period=month/);
	await expect(page).toHaveURL(/day=/);

	// The sample data has work in that month.
	const number = page.getByRole("button", { name: /^\d+ e-mails? of Piotr Żak/ });
	await number.click();
	await expect(number).toHaveAttribute("aria-pressed", "true");
	await expect(page.getByRole("combobox", { name: "Kind" }).locator("option:checked")).toHaveText(
		"E-mail",
	);
	await expect(page.getByRole("combobox", { name: "Person" }).locator("option:checked")).toHaveText(
		"Piotr Żak",
	);
	const count = Number.parseInt((await number.getAttribute("aria-label")) ?? "", 10);
	expect(count).toBeGreaterThan(20);
	const list = page.getByRole("region", { name: "Actions" }).getByRole("listitem");
	await expect(list).toHaveCount(20);
	for (let shown = 20; shown < count; shown += 20) {
		await page.getByRole("button", { name: "Show older" }).click();
		await expect(list).toHaveCount(Math.min(shown + 20, count));
	}
	await expect(list.filter({ hasText: "Piotr Żak e-mail," })).toHaveCount(count);

	await number.click();
	await expect(page).not.toHaveURL(/person=|kind=/);
	await expect(page.getByRole("combobox", { name: "Kind" }).locator("option:checked")).toHaveText(
		"All",
	);
});

test("a sales person sees their own work and deletes a mistake", async ({ browser }) => {
	const page = await openAs(browser, /^Sales Companies/, "/sales-desk");
	const company = await addLead(page);
	await page.getByRole("link", { name: "Sales desk" }).click();
	for (const [kind, comment] of [
		["call", "Wants an offer"],
		["meeting", "By mistake"],
	]) {
		await page.getByRole("button", { name: `Actions for Cloud, ${company}` }).click();
		await page.getByRole("menuitem", { name: `Log ${kind}` }).click();
		const window = page.getByRole("dialog", { name: `Log ${kind}` });
		await window.getByLabel("Comment").fill(comment ?? "");
		await window.getByRole("button", { name: `Log ${kind}` }).click();
		await expect(window).toHaveCount(0);
	}
	await page.getByRole("link", { name: "1 call · 0 e-mails · 1 meeting" }).click();
	await expect(page).toHaveURL("/sales-activity?period=day");
	const people = page.getByRole("list", { name: "Work by person" }).getByRole("heading");
	await expect(people).toHaveCount(1);
	await expect(page.getByText("Your work, next to the day before.")).toBeVisible();
	await expect(page.getByRole("combobox", { name: "Person" })).toHaveCount(0);
	await expect(page.getByText("+2")).toBeVisible();

	const list = page.getByRole("region", { name: "Actions" }).getByRole("listitem");
	await expect(list).toHaveCount(2);
	await list
		.filter({ hasText: "By mistake" })
		.getByRole("button", { name: /^Delete/ })
		.click();
	const question = page.getByRole("alertdialog", { name: "Delete this meeting?" });
	await question.getByRole("button", { name: "Delete" }).click();
	await expect(list).toHaveCount(1);
	await expect(list).toContainText("Wants an offer");
	await expect(page.getByRole("button", { name: /^0 meetings of/ })).toBeVisible();
	await page.getByRole("button", { name: /^0 e-mails of/ }).click();
	await expect(page.getByText("Nothing was logged.")).toBeVisible();
	await page.getByRole("button", { name: "Previous day" }).click();
	await expect(page.getByRole("button", { name: /^0 calls of/ })).toBeVisible();
});

test("the report of work is accessible on each device", async ({ browser }) => {
	const page = await openAs(browser, "Sales manager", "/sales-activity");
	for (const [device, size] of DEVICES) {
		await page.setViewportSize(size);
		await page.goto("/sales-activity");
		await page.getByRole("button", { name: "Previous week" }).click();
		await expect(page.getByRole("region", { name: "Actions" }).getByRole("listitem")).toHaveCount(
			20,
		);
		await page.getByRole("button", { name: /^\d+ calls? of Anna Nowak/ }).click();
		await expect(page.getByRole("combobox", { name: "Kind" }).locator("option:checked")).toHaveText(
			"Call",
		);
		await check(page, `${device}-activity`);
	}
});
