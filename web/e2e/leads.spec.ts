import { expect, type Page, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { openAs } from "./people";

/** A name that no other run has used. */
const unique = () => `E2E ${crypto.randomUUID().slice(0, 13)}`;

/** Leaves the person on the page of the new company. */
async function addCompany(page: Page) {
	const name = unique();
	await page.goto("/companies");
	await page.getByRole("button", { name: "New company" }).click();
	await page.getByRole("dialog").getByLabel("Name").fill(name);
	await page.getByRole("button", { name: "Add company" }).click();
	await expect(page.getByRole("heading", { name, level: 1 })).toBeVisible();
	return name;
}

/** Leaves the person on the page of the new lead. */
async function addLead(page: Page, title: string) {
	await page.getByRole("button", { name: "New lead" }).click();
	const form = page.getByRole("dialog", { name: "New lead" });
	await form.getByLabel("Title").fill(title);
	await form.getByLabel("Net value").fill("12 000,50");
	await form.getByRole("button", { name: "Add lead" }).click();
	await expect(page.getByRole("heading", { name: title, level: 1 })).toBeVisible();
}

test("a sales person takes a lead from the first call to a client", async ({ browser }) => {
	const page = await openAs(browser, /^Sales Companies/, "/companies");
	const company = await addCompany(page);
	await expect(page.getByRole("region", { name: "Leads" })).toContainText(
		"You have no leads here.",
	);
	await page.getByRole("button", { name: "New lead" }).click();
	const form = page.getByRole("dialog", { name: "New lead" });
	await form.getByLabel("Title").fill("New website");
	await form.getByLabel("Net value").fill("a lot");
	await form.getByRole("button", { name: "Add lead" }).click();
	await expect(form.getByLabel("Net value")).toBeFocused();
	await expect(form.getByLabel("Net value")).toHaveAttribute("aria-invalid", "true");
	await form.getByLabel("Net value").fill("12 000,50");
	await form.getByRole("button", { name: "Add lead" }).click();

	const details = page.getByRole("region", { name: "Details" });
	await expect(details).toContainText("12,000.50 PLN");
	await expect(details).toContainText("No next step");
	// Only a manager can give it to somebody else.
	await expect(page.getByRole("button", { name: "Give" })).toHaveCount(0);

	await page.getByRole("button", { name: "Offer", exact: true }).click();
	const history = page.getByRole("list", { name: "History of stages" });
	await expect(history.getByRole("listitem")).toHaveCount(2);
	await expect(page.getByRole("button", { name: "Offer", exact: true })).toHaveAttribute(
		"aria-pressed",
		"true",
	);

	await page.getByRole("button", { name: "Won" }).click();
	await page.getByRole("alertdialog").getByRole("button", { name: "Won" }).click();
	await expect(page.getByText(`New website is won. ${company} is a client.`)).toBeVisible();
	await expect(page.getByRole("button", { name: "Change" })).toHaveCount(0);
	await details.getByRole("link", { name: company }).click();
	await expect(page.getByText("Client", { exact: true })).toBeVisible();

	await page.getByRole("link", { name: "New website" }).click();
	await page.getByRole("button", { name: "Open again" }).click();
	await expect(page.getByRole("button", { name: "Offer", exact: true })).toHaveAttribute(
		"aria-pressed",
		"true",
	);
});

test("on the board a lead moves by its menu and by dragging", async ({ browser }) => {
	const page = await openAs(browser, "Sales manager", "/companies");
	const company = await addCompany(page);
	await page.goto("/leads");
	await page.getByRole("button", { name: "New lead" }).click();
	const form = page.getByRole("dialog", { name: "New lead" });
	await form.getByRole("combobox", { name: "Company" }).fill(company);
	await page.getByRole("option", { name: company }).click();
	await form.getByLabel("Title").fill("Cloud");
	await form.getByLabel("Net value").fill("500");
	await form.getByRole("button", { name: "Add lead" }).click();
	await expect(page.getByRole("heading", { name: "Cloud", level: 1 })).toBeVisible();

	await page.goto("/leads");
	await page.getByRole("searchbox", { name: "Title or company" }).fill(company);
	const column = (name: string) => page.getByRole("region", { name });
	const card = page.getByRole("listitem").filter({ hasText: company });
	const actions = page.getByRole("button", { name: `Actions for Cloud, ${company}` });
	// The board changes its height when the search arrives, and a drag would miss.
	await expect(column("Offer")).toContainText("No leads here.");
	await expect(column("New")).toContainText("500 PLN");
	await actions.click();
	await page.getByRole("menuitem", { name: "Move to Contacted" }).click();
	await expect(column("Contacted")).toContainText("Cloud");
	// The keyboard stays with the lead.
	await expect(actions).toBeFocused();

	await card.dragTo(column("Offer"));
	await expect(column("Offer")).toContainText("Cloud");
	await expect(column("Contacted")).toContainText("No leads here.");

	await actions.click();
	await page.getByRole("menuitem", { name: "Lost" }).click();
	const lost = page.getByRole("dialog", { name: "Cloud is lost" });
	await lost.getByRole("button", { name: "Close as lost" }).click();
	await expect(lost.getByLabel("Why?")).toHaveAttribute("aria-invalid", "true");
	await lost.getByLabel("Why?").fill("Too expensive");
	await lost.getByRole("button", { name: "Close as lost" }).click();
	await expect(column("Offer")).toContainText("No leads here.");

	await page.getByRole("button", { name: "List" }).click();
	const row = page.getByRole("table", { name: "Leads" }).getByRole("row", { name: /Cloud/ });
	await expect(row).toContainText("Lost");
	await page.getByRole("combobox", { name: "Stage" }).selectOption("Won");
	await expect(page.getByText("No leads match these filters.")).toBeVisible();
});

test("a lead is found by its title, and only by those who see it", async ({ browser }) => {
	const title = `Portal ${crypto.randomUUID().slice(0, 13)}`;
	const seller = await openAs(browser, /^Sales Companies/, "/companies");
	await addCompany(seller);
	await addLead(seller, title);
	await seller.goto("/leads?view=list");
	const manager = await openAs(browser, "Sales manager", "/leads?view=list");
	const other = await openAs(browser, /^Sales Companies/, "/leads?view=list");

	for (const page of [seller, manager, other]) {
		await page.getByRole("searchbox", { name: "Title or company" }).fill(title.toLowerCase());
	}
	for (const page of [seller, manager]) {
		const rows = page.getByRole("table", { name: "Leads" }).getByRole("row");
		// The other one is the head of the table.
		await expect(rows).toHaveCount(2);
		await expect(rows.last()).toContainText(title);
	}
	await expect(other.getByText("No leads match these filters.")).toBeVisible();
});

test("a lead dropped on Won asks first", async ({ browser }) => {
	const page = await openAs(browser, /^Sales Companies/, "/companies");
	await addCompany(page);
	await addLead(page, "Shop");
	await page.goto("/leads");
	const card = page.getByRole("listitem").filter({ hasText: "Shop" });
	await card.hover();
	await page.mouse.down();
	await page.mouse.move(600, 400, { steps: 5 });
	const won = page.getByText("Won", { exact: true });
	await won.hover();
	await won.hover();
	await page.mouse.up();
	await page.getByRole("alertdialog").getByRole("button", { name: "Not yet" }).click();
	await expect(page.getByRole("region", { name: "New" })).toContainText("Shop");
	await expect(won).toHaveCount(0);
});

test("a lead of somebody else does not exist, until a manager gives it", async ({ browser }) => {
	const owner = await openAs(browser, /^Sales Companies/, "/companies");
	await addCompany(owner);
	await addLead(owner, "Secret");
	const other = await openAs(browser, /^Sales Companies/, owner.url());
	await expect(other.getByRole("heading", { name: "There is no such lead" })).toBeVisible();
	const name = await other
		.getByRole("button", { name: "your account" })
		.locator("span span")
		.first()
		.innerText();

	const manager = await openAs(browser, "Sales manager", owner.url());
	await manager.getByRole("button", { name: "Give" }).click();
	await manager.getByRole("dialog").getByLabel("Owner").selectOption(name);
	await manager.getByRole("dialog").getByRole("button", { name: "Give" }).click();
	await expect(manager.getByRole("region", { name: "Details" })).toContainText(name);
	await other.reload();
	await expect(other.getByRole("heading", { name: "Secret" })).toBeVisible();
	await owner.reload();
	await expect(owner.getByRole("heading", { name: "There is no such lead" })).toBeVisible();
});

test("notes are written on the page of a company, and only the author deletes them", async ({
	browser,
}) => {
	const page = await openAs(browser, /^Sales Companies/, "/companies");
	await addCompany(page);
	const notes = page.getByRole("region", { name: "Notes" });
	await notes.getByRole("button", { name: "Add note" }).click();
	await expect(notes.getByLabel("New note")).toHaveAccessibleDescription("Write something first.");
	for (let i = 1; i <= 11; i++) {
		await notes.getByLabel("New note").fill(`Note number ${i}.`);
		await notes.getByRole("button", { name: "Add note" }).click();
		await expect(notes.getByRole("listitem").first()).toContainText(`Note number ${i}.`);
		await expect(notes.getByLabel("New note")).toHaveValue("");
	}
	await expect(notes.getByRole("listitem")).toHaveCount(10);
	await notes.getByRole("button", { name: "Show older notes" }).click();
	await expect(notes.getByRole("listitem")).toHaveCount(11);

	const other = await openAs(browser, /^Sales Companies/, page.url());
	await expect(other.getByRole("region", { name: "Notes" }).getByRole("listitem")).toHaveCount(10);
	await expect(other.getByRole("button", { name: /^Delete the note/ })).toHaveCount(0);

	await notes
		.getByRole("button", { name: /^Delete the note/ })
		.first()
		.click();
	await page.getByRole("alertdialog").getByRole("button", { name: "Delete" }).click();
	await expect(notes).not.toContainText("Note number 11.");
});

test("the pages of leads are accessible", async ({ browser }) => {
	const page = await openAs(browser, "Sales manager", "/leads");
	for (const [device, size] of DEVICES) {
		await page.setViewportSize(size);
		await page.goto("/leads");
		await expect(
			page.getByRole("region", { name: "Offer" }).getByRole("listitem").first(),
		).toBeVisible();
		await expect(page.getByText("Loading")).toHaveCount(0);
		await check(page, `${device}-leads-board`);
		await page.getByRole("button", { name: "New lead" }).click();
		await page.getByRole("combobox", { name: "Company" }).fill("biuro");
		await expect(page.getByRole("option").first()).toBeVisible();
		// The open choices are outside of the regions of the page, as an open menu is.
		await check(page, `${device}-lead-new`, "region");
		await page.goto("/leads?view=list");
		await expect(page.getByRole("button", { name: "Count all" })).toBeVisible();
		await check(page, `${device}-leads-list`);
		await page.goto("/leads?view=list&stage=won");
		await page
			.getByRole(device === "phone" ? "list" : "table", { name: "Leads" })
			.getByRole("link")
			.first()
			.click();
		await expect(page.getByRole("list", { name: "History of stages" })).toBeVisible();
		await check(page, `${device}-lead`);
		await page.getByRole("region", { name: "Details" }).getByRole("link").first().click();
		await expect(page.getByRole("region", { name: "Leads" })).toBeVisible();
		await expect(page.getByText("Loading")).toHaveCount(0);
		await check(page, `${device}-company-leads`);
	}
});
