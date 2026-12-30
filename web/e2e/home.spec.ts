import { expect, type Page, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { openAs } from "./people";

const SALES = /^Sales Companies/;

/** Leaves the person on the page of a new lead of a new company. */
async function addLead(page: Page) {
	const company = `E2E ${crypto.randomUUID().slice(0, 13)}`;
	await page.goto("/companies");
	await page.getByRole("button", { name: "New company" }).click();
	await page.getByRole("dialog").getByLabel("Name").fill(company);
	await page.getByRole("button", { name: "Add company" }).click();
	await expect(page.getByRole("heading", { name: company, level: 1 })).toBeVisible();
	await page.getByRole("button", { name: "New lead" }).click();
	const form = page.getByRole("dialog", { name: "New lead" });
	await form.getByLabel("Title").fill("Cloud");
	await form.getByLabel("Net value").fill("500");
	await form.getByRole("button", { name: "Add lead" }).click();
	await expect(page.getByRole("heading", { name: "Cloud", level: 1 })).toBeVisible();
	return company;
}

test("the home page shows what waits, until it is done", async ({ browser }) => {
	const page = await openAs(browser, SALES, "/");
	const tile = (name: string) =>
		page.getByRole("list", { name: "What waits" }).getByRole("link", { name });
	await expect(tile("Open leads")).toHaveText("Open leads0");
	await expect(page.getByText("Everything is done.")).toBeVisible();
	await expect(page.getByText("Each open lead has a next step.")).toBeVisible();

	const company = await addLead(page);
	await page.getByRole("link", { name: "Home" }).click();
	await expect(tile("Without a next step")).toHaveText("Without a next step1");
	const waiting = page.getByRole("list", { name: "Leads without a next step" });
	await expect(waiting).toContainText(company);
	await waiting.getByRole("link", { name: "Cloud" }).click();
	await page.getByRole("button", { name: "Plan next step" }).click();
	const plan = page.getByRole("dialog", { name: "Plan next step" });
	await plan.getByLabel("Title").fill("Call them");
	await plan.getByLabel("Starts", { exact: true }).fill("5 Jan 2026");
	await plan.getByRole("button", { name: "Add task" }).click();
	await expect(plan).toHaveCount(0);

	await page.getByRole("link", { name: "Home" }).click();
	await expect(tile("Overdue tasks")).toHaveText("Overdue tasks1");
	await expect(tile("Without a next step")).toHaveText("Without a next step0");
	await page.getByRole("button", { name: "Done: Call them" }).click();
	await expect(tile("Overdue tasks")).toHaveText("Overdue tasks0");
	await expect(waiting).toContainText(company);
});

test("the history says who changed what", async ({ browser }) => {
	const page = await openAs(browser, SALES, "/");
	const company = await addLead(page);
	await page.getByRole("button", { name: "Change", exact: true }).click();
	await page.getByRole("dialog").getByLabel("Net value").fill("750,50");
	await page.getByRole("button", { name: "Save" }).click();
	await expect(page.getByRole("dialog")).toHaveCount(0);
	await page.getByRole("button", { name: "Offer" }).click();
	await expect(page.getByRole("button", { name: "Offer" })).toHaveAttribute("aria-pressed", "true");

	await page.getByRole("button", { name: "History" }).click();
	const changes = page.getByRole("dialog", { name: "History of Cloud" }).getByRole("listitem");
	await expect(changes).toHaveCount(3);
	await expect(changes.nth(0)).toContainText("StageNewOffer");
	await expect(changes.nth(1)).toContainText("Net value500750.50");
	await expect(changes.nth(2)).toContainText("added it");
	await expect(changes.nth(2)).toContainText(company);
	await expect(changes.nth(2)).toContainText(/OwnerPerson e2e-/);
	await page.keyboard.press("Escape");

	await page.getByRole("link", { name: company }).click();
	await page.getByRole("button", { name: "Change", exact: true }).click();
	const form = page.getByRole("dialog");
	await form.getByLabel("Industry").selectOption("Legal");
	await form.getByLabel("Phone").fill("+48 22 555 01 99");
	await form.getByRole("button", { name: "Save" }).click();
	await expect(form).toHaveCount(0);
	await page.getByRole("button", { name: "History" }).click();
	await expect(changes).toHaveCount(0);
	const ofCompany = page
		.getByRole("dialog", { name: `History of ${company}` })
		.getByRole("listitem");
	await expect(ofCompany).toHaveCount(2);
	await expect(ofCompany.first()).toContainText("Industry–Not givenLegal");
	await expect(ofCompany.last()).toContainText("CountryPoland");
});

test("the home page and the history are accessible", async ({ browser }) => {
	const page = await openAs(browser, "Sales manager", "/");
	for (const [device, size] of DEVICES) {
		await page.setViewportSize(size);
		await page.goto("/");
		await expect(page.getByRole("list", { name: "Leads without a next step" })).toBeVisible();
		await expect(page.getByRole("list", { name: "What waits" })).toBeVisible();
		await check(page, `${device}-home`);
		await page.goto("/leads?view=list&stage=won&sort=createdAt");
		await page
			.getByRole("table", { name: "Leads" })
			.or(page.getByRole("list", { name: "Leads" }))
			.locator("visible=true")
			.first()
			.getByRole("link")
			.first()
			.click();
		await page.getByRole("button", { name: "History" }).click();
		await expect(page.getByRole("list", { name: "Changes" })).toBeVisible();
		await check(page, `${device}-history`);
	}
});
