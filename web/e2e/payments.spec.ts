import { expect, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { ACCOUNTANT, finishWork, issue, openCharges, openDraft } from "./invoices";
import { openAs } from "./people";

test("a payment settles an invoice, until it is withdrawn", async ({ browser }) => {
	test.setTimeout(60_000);
	const client = await finishWork(browser);
	const { page } = await openCharges(browser, client);
	await openDraft(page, client);
	const number = await issue(page);
	await page.getByRole("link", { name: client }).click();
	await expect(page.getByText("To pay 1,230.00 PLN")).toBeVisible();

	await page.getByRole("button", { name: "New payment" }).click();
	const form = page.getByRole("dialog", { name: "New payment" });
	await expect(form.getByLabel("Client")).toHaveCount(0);
	const covers = form.getByRole("list", { name: "What it covers" });
	await form.getByLabel("Amount").fill("1 300,50");
	await expect(covers).toContainText(`${number}, due`);
	await expect(covers).toContainText("1,230.00, all of it");
	await expect(covers).toContainText("Waits for the next invoice70.50");
	await form.getByLabel("Amount").fill("200");
	await expect(covers).toContainText("200.00 of 1,230.00");
	await expect(covers).not.toContainText("Waits");
	await form.getByLabel("Amount").fill("1230");
	await form.getByLabel("Title of the transfer").fill(number);
	await form.getByRole("button", { name: "Add payment" }).click();
	await expect(page.getByText("Everything is settled")).toBeVisible();

	await page.getByRole("link", { name: "Payments", exact: true }).click();
	await page.getByRole("searchbox").fill(client.toLowerCase());
	const table = page.getByRole("table", { name: "Payments" });
	await expect(table.getByRole("row")).toHaveCount(2);
	await table.getByRole("button", { name: /^Withdraw/ }).click();
	const reason = page.getByRole("dialog");
	await reason.getByRole("button", { name: "Withdraw payment" }).click();
	await expect(reason).toContainText("Enter why it is withdrawn.");
	await reason.getByLabel("Reason").fill("Another client");
	await reason.getByRole("button", { name: "Withdraw payment" }).click();
	await expect(table).toContainText("Withdrawn Another client");
	await expect(table.getByRole("button", { name: /^Withdraw/ })).toHaveCount(0);

	await page.getByRole("link", { name: "Receivables" }).click();
	const row = page
		.getByRole("table", { name: "Receivables in PLN" })
		.getByRole("row", { name: client });
	await expect(row).toContainText("1,230.00");
	await row.getByRole("link").click();
	await expect(page.getByText("To pay 1,230.00 PLN")).toBeVisible();
	await page.getByRole("button", { name: "Change the days to pay" }).click();
	const days = page.getByRole("dialog");
	await days.getByLabel("Days").fill("200");
	await days.getByRole("button", { name: "Save" }).click();
	await expect(days).toContainText("Enter from 0 to 120 days.");
	await days.getByLabel("Days").fill("30");
	await days.getByRole("button", { name: "Save" }).click();
	await expect(days).toHaveCount(0);
	await expect(page.getByRole("region", { name: "Details" })).toContainText("Days to pay30");
	await page.getByRole("button", { name: "EUR" }).click();
	await expect(page.getByText("There is nothing in EUR.")).toBeVisible();
});

test("receivables can be seen for a day in the past", async ({ browser }) => {
	const page = await openAs(browser, "Sales manager", "/receivables");
	await expect(page.getByRole("table", { name: "Receivables in PLN" })).toBeVisible();
	const day = page.getByRole("textbox", { name: "As of" }).or(page.getByLabel("As of")).first();
	await day.fill("1 Jan 20");
	await expect(page.getByText("Everything was paid on this day.")).toBeVisible();
	await expect(page).toHaveURL(/day=2020-01-01/);
	await day.fill("soon");
	await expect(page.getByText("Enter a day like 30 Dec 2026.")).toBeVisible();

	await page.goto("/payments");
	await expect(page.getByRole("table", { name: "Payments" })).toBeVisible();
	await expect(page.getByRole("button", { name: /^(New payment|Withdraw)/ })).toHaveCount(0);
	await page.goto("/receivables/none");
	await expect(page.getByRole("heading", { name: "There is no such client" })).toBeVisible();
});

for (const [device, size] of DEVICES) {
	test(`payments and the home page of an accountant are accessible on a ${device}`, async ({
		browser,
	}) => {
		test.setTimeout(60_000);
		const page = await openAs(browser, ACCOUNTANT, "/");
		await page.setViewportSize(size);
		await expect(page.getByRole("link", { name: /^Overdue invoices/ })).not.toHaveText(
			/invoices0$/,
		);
		await expect(page.getByRole("list", { name: "Late with payment" })).toBeVisible();
		await check(page, `${device}-billing-home`);

		await page.goto("/payments");
		await expect(page.getByRole("button", { name: /^Withdraw/ }).first()).toBeVisible();
		await check(page, `${device}-payments`);

		await page.goto("/receivables");
		await expect(page.getByRole("region", { name: "PLN" })).toBeVisible();
		await check(page, `${device}-receivables`);
		// From the sample: the one that is late for the longest or with the most.
		await page.getByRole("region", { name: "PLN" }).getByRole("link").first().click();
		await expect(page.getByText(/^To pay/)).toBeVisible();
		await check(page, `${device}-account`);
		await page.getByRole("button", { name: "New payment" }).click();
		await page.getByLabel("Amount").fill("500");
		await expect(page.getByRole("list", { name: "What it covers" })).toBeVisible();
		await check(page, `${device}-new-payment`);
	});
}
