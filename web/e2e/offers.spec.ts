import { expect, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { act } from "./clients";
import { addLead } from "./newLead";
import { addOffer, addOfferLine } from "./newOffer";
import { openAs } from "./people";
import { pictureFile } from "./pictureFile";

const SALES = /^Sales Companies/;

test("an offer goes from a draft to a won lead", async ({ browser }) => {
	test.setTimeout(60_000);
	const page = await openAs(browser, SALES, "/companies");
	const company = await addLead(page);
	const number = await addOffer(page);

	await page.getByRole("button", { name: "Approve" }).click();
	await expect(page.getByRole("alert")).toContainText("Add a line first.");

	await page.getByRole("button", { name: "New line" }).click();
	const form = page.getByRole("dialog", { name: "New line" });
	await form.getByLabel("Description").fill("Pages");
	await form.getByLabel("Quantity").fill("two");
	await form.getByLabel("Net price").fill("1 000,50");
	await form.getByRole("button", { name: "Add line" }).click();
	await expect(form.getByLabel("Quantity")).toBeFocused();
	await form.getByLabel("Quantity").fill("2");
	await form.getByRole("button", { name: "Add line" }).click();
	await expect(page.getByText("Net total 2,001.00 PLN")).toBeVisible();
	await addOfferLine(page, "Hosting", "100");
	await expect(page.getByText("Net total 2,101.00 PLN")).toBeVisible();
	await act(page, "Hosting", "Remove");
	await page.getByRole("alertdialog").getByRole("button", { name: "Remove" }).click();
	await expect(page.getByText("Net total 2,001.00 PLN")).toBeVisible();

	await page.getByRole("button", { name: "Approve" }).click();
	await page.getByRole("button", { name: "Mark as sent" }).click();
	await page.getByRole("alertdialog").getByRole("button", { name: "Mark as sent" }).click();
	await expect(page.getByRole("button", { name: "Won" })).toBeVisible();
	for (const name of ["New line", "Change", "Back to draft", /^Actions for/]) {
		await expect(page.getByRole("button", { name })).toHaveCount(0);
	}

	const details = page.getByRole("region", { name: "Details" });
	await details.getByRole("link", { name: "Cloud" }).click();
	await expect(page.getByRole("button", { name: "Offer", exact: true })).toHaveAttribute(
		"aria-pressed",
		"true",
	);
	await page.getByRole("link", { name: number }).click();
	await page.getByRole("button", { name: "Won" }).click();
	await page.getByRole("alertdialog").getByRole("button", { name: "Won" }).click();
	await expect(page.getByText(`${number} is won, and so is the lead.`)).toBeVisible();

	await details.getByRole("link", { name: "Cloud" }).click();
	await expect(details).toContainText("2,001 PLN");
	await expect(page.getByRole("button", { name: "Open again" })).toBeVisible();
	await expect(page.getByRole("button", { name: "New offer" })).toHaveCount(0);

	await page.goto("/offers");
	await page.getByRole("searchbox").fill(company.toLowerCase());
	await page.getByRole("combobox", { name: "Status" }).selectOption("Won");
	const table = page.getByRole("table", { name: "Offers" });
	await expect(table.getByRole("row")).toHaveCount(2);
	await expect(table).toContainText(number);
});

test("a change of somebody else is not lost, and what was typed stays", async ({ browser }) => {
	test.setTimeout(60_000);
	const page = await openAs(browser, SALES, "/companies");
	await addLead(page);
	await addOffer(page);
	await addOfferLine(page, "Pages", "1000");
	const manager = await openAs(browser, "Sales manager", page.url());
	const stranger = await openAs(browser, SALES, page.url());
	await expect(stranger.getByRole("heading", { name: "There is no such offer" })).toBeVisible();

	await act(page, "Pages", "Change");
	const form = page.getByRole("dialog", { name: "Change line" });
	await form.getByLabel("Net price").fill("900");
	await addOfferLine(manager, "Hosting", "100");
	await form.getByRole("button", { name: "Save" }).click();
	await expect(form.getByText("Someone changed this in the meantime.")).toBeVisible();
	await expect(form.getByLabel("Net price")).toHaveValue("900");
	await form.getByRole("button", { name: "Load current data" }).click();
	await expect(form.getByLabel("Net price")).toHaveValue("1000");
	await form.getByLabel("Net price").fill("900");
	await form.getByRole("button", { name: "Save" }).click();
	await expect(page.getByText("Net total 1,000.00 PLN")).toBeVisible();

	await page.getByRole("button", { name: "Approve" }).click();
	await page.getByRole("button", { name: "Mark as sent" }).click();
	await page.getByRole("alertdialog").getByRole("button", { name: "Mark as sent" }).click();
	await page.getByRole("button", { name: "Lost" }).click();
	const lost = page.getByRole("dialog", { name: /is lost$/ });
	await lost.getByRole("button", { name: "Close as lost" }).click();
	await expect(lost.getByLabel("Why?")).toHaveAttribute("aria-invalid", "true");
	await lost.getByLabel("Why?").fill("Too expensive");
	await lost.getByRole("button", { name: "Close as lost" }).click();
	await expect(page.getByRole("region", { name: "Details" })).toContainText("Too expensive");

	await page.getByRole("button", { name: "History" }).click();
	await expect(page.getByRole("list", { name: "Changes" })).toContainText("Too expensive");
});

test("an approved offer is a PDF with the logo of the company", async ({ browser }) => {
	test.setTimeout(60_000);
	const page = await openAs(browser, SALES, "/companies");
	await addLead(page);
	const lead = page.url();
	const details = page.getByRole("region", { name: "Details" });
	await details.getByRole("link", { name: /^E2E/ }).click();
	await page.getByRole("button", { name: "Add logo" }).click();
	const form = page.getByRole("dialog", { name: "Add logo" });
	await form.getByRole("button", { name: "Save logo" }).click();
	await expect(form.getByLabel("Logo")).toHaveAccessibleDescription(/Choose a file\./);
	await form.getByLabel("Logo").setInputFiles(await pictureFile(page));
	await expect(form.getByText("This is how it will look.")).toBeVisible();
	await check(page, "company-logo");
	await form.getByRole("button", { name: "Save logo" }).click();
	await expect(form).toHaveCount(0);
	const logo = page.locator('img[src^="/api/crm/company-logos/"]');
	await expect.poll(() => logo.evaluate((image: HTMLImageElement) => image.naturalWidth)).toBe(600);

	await page.goto(lead);
	const number = await addOffer(page);
	await addOfferLine(page, "Pages", "1000");
	await expect(details.getByText("PDF")).toHaveCount(0);
	await page.getByRole("button", { name: "Approve" }).click();
	const link = details.getByRole("link", { name: "Download PDF" });
	await expect(link).toBeVisible({ timeout: 20_000 });
	await check(page, "offer-pdf");
	const download = page.waitForEvent("download");
	await link.click();
	expect((await download).suggestedFilename()).toBe(`${number}.pdf`);
	await (await download).saveAs(`test-results/${test.info().project.name}-offer.pdf`);

	await page.getByRole("button", { name: "Back to draft" }).click();
	await expect(link).toHaveCount(0);
	await details.getByRole("link", { name: /^E2E/ }).click();
	await page.getByRole("button", { name: "Remove logo" }).click();
	await expect(logo).toHaveCount(0);
	await expect(page.getByRole("button", { name: "Add logo" })).toBeVisible();
});

test("a draft can be deleted", async ({ browser }) => {
	const page = await openAs(browser, SALES, "/companies");
	await addLead(page);
	await addOffer(page);
	await page.getByRole("button", { name: "Delete draft" }).click();
	await page.getByRole("alertdialog").getByRole("button", { name: "Delete draft" }).click();
	await expect(page.getByText("There are no offers yet.", { exact: false })).toBeVisible();
});

test("the pages of offers are accessible", async ({ browser }) => {
	test.setTimeout(60_000);
	const page = await openAs(browser, SALES, "/companies");
	await addLead(page);
	const lead = page.url();
	await addOffer(page);
	await addOfferLine(page, "Pages", "1000");
	const offer = page.url();
	for (const [device, size] of DEVICES) {
		await page.setViewportSize(size);
		await page.goto(offer);
		await expect(page.getByText("Net total")).toBeVisible();
		await check(page, `${device}-offer`);
		await page.getByRole("button", { name: "New line" }).click();
		await check(page, `${device}-offer-line`);
		await page.goto("/offers");
		await expect(page.getByRole("link", { name: /^OF-/ }).first()).toBeVisible();
		await check(page, `${device}-offers`);
		await page.goto(lead);
		await expect(page.getByRole("list", { name: "Offers" })).toBeVisible();
		await expect(page.getByText("Loading")).toHaveCount(0);
		await check(page, `${device}-lead-offers`);
	}
});
