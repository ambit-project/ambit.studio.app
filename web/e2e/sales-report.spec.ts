import { expect, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { openAs } from "./people";

test("a month of the report leads to the leads won in it", async ({ browser }) => {
	const page = await openAs(browser, "Sales manager", "/sales-report");
	const year = new Date().getFullYear();
	await page.getByRole("button", { name: "Previous year" }).click();
	await expect(page).toHaveURL(`/sales-report?year=${year - 1}`);
	const report = page.getByRole("table", { name: "Sales by month" });
	// The sample data has sales in each of the last months of that year.
	const row = report.getByRole("row", { name: /^November/ });
	await expect(report.getByRole("row")).toHaveCount(14);
	const count = Number(await row.getByRole("cell").nth(1).innerText());
	expect(count).toBeGreaterThan(0);
	await row.getByRole("link").click();

	const leads = page.getByRole("table", { name: "Leads" }).getByRole("row");
	await expect(leads).toHaveCount(count + 1);
	await expect(
		page.getByRole("button", { name: `Closed in November ${year - 1}, PLN` }),
	).toBeVisible();
	await page.getByRole("button", { name: /^Count/ }).click();
	await expect(page.getByText(new RegExp(`\\b${count}\\b`)).first()).toBeVisible();
	await page.getByRole("button", { name: /Closed in/ }).click();
	await expect(page).toHaveURL("/leads?view=list&stage=won");
});

test("a sales person sees only their own sales", async ({ browser }) => {
	const page = await openAs(browser, /^Sales Companies/, "/sales-report?currency=EUR&year=1");
	await expect(page.getByText("Leads won by you.")).toBeVisible();
	await expect(page.getByRole("button", { name: "EUR" })).toHaveAttribute("aria-pressed", "true");
	await expect(page.getByRole("button", { name: "Next year" })).toBeDisabled();
	const total = page.getByRole("row", { name: /^Total/ });
	await expect(total.getByRole("cell").first()).toHaveText("0");
	await page.goto("/sales-report?year=2099");
	await expect(page.getByText("This year has not started yet.")).toBeVisible();
});

test("the sales report is accessible", async ({ browser }) => {
	const page = await openAs(browser, "Sales manager", "/sales-report");
	for (const [device, size] of DEVICES) {
		await page.setViewportSize(size);
		await expect(page.getByText("so far").locator("visible=true")).toBeVisible();
		await check(page, `${device}-sales-report`);
	}
});
