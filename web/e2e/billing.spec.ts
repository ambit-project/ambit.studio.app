import { type Browser, expect, type Page, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { act, addProject, DELIVERY, winClient } from "./clients";
import { openAs } from "./people";

const ACCOUNTANT = /^Accountant/;

/** A new client with finished work. Returns the name of the client. */
async function finishWork(browser: Browser) {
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
async function openCharges(browser: Browser, client: string) {
	const page = await openAs(browser, ACCOUNTANT, "/to-invoice");
	const region = page.getByRole("region", { name: client });
	await expect(async () => {
		await page.reload();
		await expect(region).toBeVisible({ timeout: 1500 });
	}).toPass({ timeout: 20_000 });
	return { page, region };
}

const openDraft = async (page: Page, client: string) => {
	await page.getByRole("button", { name: `Prepare draft for ${client}` }).click();
	await page.getByRole("link", { name: "Go to drafts" }).click();
	await page.getByRole("searchbox").fill(client.toLowerCase());
	const table = page.getByRole("table", { name: "Invoices" });
	await expect(table.getByRole("row")).toHaveCount(2);
	await table.getByRole("link", { name: "Draft" }).click();
	await expect(page.getByRole("heading", { name: "Draft", level: 1 })).toBeVisible();
};

test("finished work becomes an invoice, and a mistake a correction", async ({ browser }) => {
	test.setTimeout(60_000);
	const client = await finishWork(browser);
	const { page, region } = await openCharges(browser, client);
	await expect(region).toContainText("1,000 PLN");
	await openDraft(page, client);

	await page.getByRole("button", { name: "New line" }).click();
	const form = page.getByRole("dialog", { name: "New line" });
	await form.getByLabel("Description").fill("Book");
	await form.getByLabel("Quantity").fill("two");
	await form.getByLabel("Net price").fill("10,50");
	await form.getByLabel("VAT").selectOption("5%");
	await form.getByRole("button", { name: "Add line" }).click();
	await expect(form.getByLabel("Quantity")).toBeFocused();
	await form.getByLabel("Quantity").fill("2");
	await form.getByRole("button", { name: "Add line" }).click();
	const sums = page.getByRole("table", { name: "Sums" });
	await expect(sums).toContainText("1,021.00");
	await expect(sums).toContainText("1,252.05");
	await act(page, "Book", "Remove");
	await page.getByRole("alertdialog").getByRole("button", { name: "Remove" }).click();
	await expect(sums).toContainText("1,230.00");

	await page.getByRole("button", { name: "Issue", exact: true }).click();
	await page.getByRole("dialog").getByRole("button", { name: "Issue", exact: true }).click();
	await expect(page.getByText(/^Issued as FV\/\d{4}\/\d{4}\.$/)).toBeVisible();
	const number = await page.getByRole("heading", { level: 1 }).innerText();
	for (const name of [/^Issue$/, "Delete draft", "New line", /^Actions for/]) {
		await expect(page.getByRole("button", { name })).toHaveCount(0);
	}

	await page.getByRole("button", { name: "Correct" }).click();
	await page.getByRole("dialog").getByLabel("Reason").fill("A discount was missing");
	await page.getByRole("button", { name: "Prepare correction" }).click();
	await expect(page.getByRole("heading", { name: "Draft of a correction" })).toBeVisible();
	await act(page, "Pages", "Change");
	const right = page.getByRole("dialog", { name: "What is right: Pages" });
	await expect(right.getByLabel("Net price")).toHaveValue("1000");
	await expect(right.getByLabel("Description")).toHaveCount(0);
	await right.getByLabel("Net price").fill("900");
	await right.getByRole("button", { name: "Save" }).click();
	await expect(page.getByRole("table", { name: "Sums" })).toContainText("-123.00");
	await page.getByRole("button", { name: "Issue", exact: true }).click();
	await page.getByRole("dialog").getByRole("button", { name: "Issue", exact: true }).click();
	await expect(page.getByText(/^Issued as KOR\//)).toBeVisible();

	await page.getByRole("link", { name: number }).click();
	const details = page.getByRole("region", { name: "Details" });
	await expect(details).toContainText("1,107.00 PLN");
	await expect(details.getByRole("link", { name: /^KOR/ })).toBeVisible();
});

test("what is skipped or deleted waits again", async ({ browser }) => {
	test.setTimeout(60_000);
	const client = await finishWork(browser);
	const { page, region } = await openCharges(browser, client);
	await region.getByRole("button", { name: `Skip Pages, ${client}` }).click();
	await page.getByRole("dialog").getByLabel("Reason").fill("A gift");
	await page.getByRole("dialog").getByRole("button", { name: "Do not invoice" }).click();
	await expect(region).toHaveCount(0);
	await page.getByRole("button", { name: "Not invoiced" }).click();
	await expect(region).toContainText("A gift");
	await region.getByRole("button", { name: `Restore Pages, ${client}` }).click();
	await expect(region).toHaveCount(0);
	await page.getByRole("button", { name: "Waiting" }).click();

	await openDraft(page, client);
	await page.getByRole("button", { name: "Delete draft" }).click();
	await page.getByRole("alertdialog").getByRole("button", { name: "Delete draft" }).click();
	await expect(page.getByRole("heading", { name: "Invoices", level: 1 })).toBeVisible();
	await page.getByRole("link", { name: "To invoice" }).click();
	await expect(region).toBeVisible();
});

for (const [device, size] of DEVICES) {
	test(`billing is accessible on a ${device}, and on paper only the invoice is left`, async ({
		browser,
	}) => {
		test.setTimeout(60_000);
		const page = await openAs(browser, ACCOUNTANT, "/to-invoice");
		await page.setViewportSize(size);
		await expect(page.getByRole("region").first()).toBeVisible();
		await check(page, `${device}-to-invoice`);

		await page.goto("/invoices");
		const search = page.getByRole("searchbox");
		await expect(page.getByRole("button", { name: "Next" })).toBeVisible();
		await check(page, `${device}-invoices`);
		await page.getByRole("button", { name: "Our company" }).click();
		await expect(page.getByLabel("Tax number (NIP)")).toHaveValue("5260250274");
		await check(page, `${device}-seller`);
		await page.keyboard.press("Escape");

		// From the sample.
		await search.fill("KOR/");
		await page.getByRole("link", { name: /^KOR/ }).first().click();
		await expect(page.getByRole("table", { name: "Sums" })).toBeVisible();
		await check(page, `${device}-correction`);
		await page.getByRole("region", { name: "Details" }).getByRole("link").click();
		await expect(page.getByRole("heading", { name: /^FV/ })).toBeVisible();
		await expect(page.getByRole("table", { name: "Sums" })).toBeVisible();
		await check(page, `${device}-invoice`);

		await page.emulateMedia({ media: "print" });
		// As on a sheet of A4, which is narrower than a tablet.
		await page.setViewportSize({ width: 718, height: 1000 });
		await expect(page.getByRole("table", { name: "Lines" })).toBeVisible();
		await expect(page.getByRole("button")).toHaveCount(0);
		await expect(page.getByRole("navigation")).toHaveCount(0);
		await expect(page.getByRole("region", { name: "Details" })).toHaveCount(0);
		await check(page, `${device}-paper`);
	});
}

test("a sales manager only looks", async ({ browser }) => {
	const page = await openAs(browser, "Sales manager", "/to-invoice");
	await expect(page.getByRole("region").first()).toBeVisible();
	await expect(page.getByRole("button", { name: /^(Prepare|Skip)/ })).toHaveCount(0);
	await page.goto("/invoices");
	await page.getByRole("link", { name: /^FV/ }).first().click();
	await expect(page.getByRole("button", { name: "Print" })).toBeVisible();
	await expect(page.getByRole("button", { name: "Correct" })).toHaveCount(0);
	await page.goto("/invoices/none");
	await expect(page.getByRole("heading", { name: "There is no such invoice" })).toBeVisible();
});
