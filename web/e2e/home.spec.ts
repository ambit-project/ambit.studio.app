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

test("the desk of a sales person: choose a company, log a call, plan what is next", async ({
	browser,
}) => {
	const page = await openAs(browser, SALES, "/");
	const tile = (name: string) =>
		page.getByRole("list", { name: "What waits" }).getByRole("link", { name });
	const today = page.getByText(/^Today: /);
	const column = page.getByRole("region", { name: "New", exact: true });
	const recent = page.getByRole("list", { name: "Recent companies" }).getByRole("button");
	await expect(tile("Open leads")).toHaveText("Open leads0");
	await expect(page.getByText("Everything is done.")).toBeVisible();
	await expect(today).toHaveText("Today: 0 calls · 0 e-mails · 0 meetings");

	const first = await addLead(page);
	const second = await addLead(page);
	await page.getByRole("link", { name: "Home" }).click();
	await expect(tile("Without a next step")).toHaveText("Without a next step2");
	await expect(column.getByRole("listitem")).toHaveCount(2);
	await expect(recent).toHaveCount(0);

	const search = page.getByRole("combobox", { name: "Work with a company" });
	await search.fill(first);
	await page.getByRole("option", { name: first }).click();
	await expect(page).toHaveURL(/company=/);
	await expect(search).toHaveValue("");
	await expect(column.getByRole("listitem")).toHaveCount(1);
	await expect(column).toContainText(first);
	const bar = page.getByRole("region", { name: first });
	await expect(bar).toContainText("Nothing has been logged yet.");

	// Without a mouse from here to the saved call. The only open lead is already chosen.
	await expect(bar.getByRole("button", { name: "Log call" })).toBeFocused();
	await page.keyboard.press("Enter");
	const window = page.getByRole("dialog", { name: `Log call: ${first}` });
	await expect(window.getByLabel("Comment")).toBeFocused();
	await expect(window.getByLabel("Lead").locator("option:checked")).toHaveText("Cloud");
	await page.keyboard.type("Wants an offer");
	await page.keyboard.press("Enter");
	await expect(page.getByText(`Call logged: ${first}.`)).toBeVisible();
	await expect(bar.getByRole("list", { name: "Latest actions" })).toContainText("Wants an offer");
	await expect(today).toHaveText("Today: 1 call · 0 e-mails · 0 meetings");

	await page.getByRole("button", { name: "Plan next step" }).click();
	const plan = page.getByRole("dialog", { name: "New task" });
	await plan.getByLabel("Title").fill("Send the offer");
	await plan.getByLabel("Starts", { exact: true }).fill("5 Jan 2026");
	await plan.getByRole("button", { name: "Add task" }).click();
	await expect(plan).toHaveCount(0);
	const tasks = page.getByRole("list", { name: "My tasks" });
	await expect(tasks).toContainText("Send the offer");
	await expect(tile("Overdue tasks")).toHaveText("Overdue tasks1");

	await page.getByRole("button", { name: "Show leads of all companies" }).click();
	await expect(search).toBeFocused();
	await expect(column.getByRole("listitem")).toHaveCount(2);

	// From the menu of a lead, without choosing its company first.
	await page.getByRole("button", { name: `Actions for Cloud, ${second}` }).click();
	await page.getByRole("menuitem", { name: "Log e-mail" }).click();
	const mail = page.getByRole("dialog", { name: `Log e-mail: Cloud, ${second}` });
	await mail.getByLabel("When", { exact: true }).fill("5 Jan 2026");
	await mail.getByRole("button", { name: "Log e-mail" }).click();
	await expect(mail).toContainText("Enter a time from the last 7 days.");
	await mail.getByRole("button", { name: "Cancel" }).click();
	await page.getByRole("alertdialog").getByRole("button", { name: "Discard" }).click();
	await expect(recent).toHaveText([first]);

	await page.getByRole("button", { name: `Actions for Cloud, ${second}` }).click();
	await page.getByRole("menuitem", { name: "Log e-mail" }).click();
	await mail.getByRole("button", { name: "Log e-mail" }).click();
	await expect(today).toHaveText("Today: 1 call · 1 e-mail · 0 meetings");
	await expect(recent).toHaveText([second, first]);
});

test("tasks are of a day or of a week, and a follow-up says how it was done", async ({
	browser,
}) => {
	const page = await openAs(browser, SALES, "/");
	await addLead(page);
	const tile = (name: string) =>
		page.getByRole("list", { name: "What waits" }).getByRole("link", { name });
	const add = async (title: string, day: string) => {
		await page.getByRole("button", { name: "Plan next step" }).click();
		const plan = page.getByRole("dialog", { name: "Plan next step" });
		await plan.getByLabel("Title").fill(title);
		await plan.getByLabel("Starts", { exact: true }).fill(day);
		await plan.getByRole("button", { name: "Add task" }).click();
		await expect(plan).toHaveCount(0);
	};
	const inDays = (days: number) => {
		const date = new Date();
		date.setDate(date.getDate() + days);
		return date.toLocaleDateString("en-GB", { day: "numeric", month: "short", year: "numeric" });
	};
	await add("Late", "5 Jan 2026");
	await add("Soon", inDays(6));
	await add("Later", inDays(7));

	await page.getByRole("link", { name: "Home" }).click();
	const tasks = page.getByRole("list", { name: "My tasks" }).getByRole("listitem");
	await expect(tile("Overdue tasks")).toHaveText("Overdue tasks1");
	await expect(tile("Without a next step")).toHaveText("Without a next step0");
	await expect(tasks).toHaveCount(1);
	await page.getByRole("button", { name: "Week" }).click();
	await expect(page).toHaveURL(/tasks=week/);
	await expect(tasks).toHaveCount(2);

	await page.getByRole("button", { name: "Done: Late" }).click();
	const done = page.getByRole("dialog", { name: "Done: Late" });
	await done.getByLabel("What did you do?").selectOption("Something else");
	await expect(done.getByLabel("Comment")).toHaveCount(0);
	await done.getByLabel("What did you do?").selectOption("Meeting");
	await done.getByLabel("Comment").fill("They liked it");
	await done.getByRole("button", { name: "Done" }).click();
	await expect(tile("Overdue tasks")).toHaveText("Overdue tasks0");
	await expect(tasks).toHaveCount(1);
	await expect(page.getByText(/^Today: /)).toHaveText("Today: 0 calls · 0 e-mails · 1 meeting");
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
	for (const [device, size] of [...DEVICES, ["wide", { width: 1440, height: 900 }]] as const) {
		await page.setViewportSize(size);
		await page.goto("/?tasks=week");
		await expect(page.getByRole("list", { name: "What waits" })).toBeVisible();
		await expect(page.getByRole("region", { name: "Offer" }).getByRole("listitem")).not.toHaveCount(
			0,
		);
		await check(page, `${device}-home`);
		await page.getByRole("combobox", { name: "Work with a company" }).fill("a");
		await page.getByRole("option").first().click();
		await expect(page.getByRole("list", { name: "Contacts" })).toBeVisible();
		await check(page, `${device}-home-company`);
		await page.getByRole("button", { name: "Log meeting" }).click();
		await expect(page.getByRole("dialog").getByLabel("When", { exact: true })).toBeVisible();
		await check(page, `${device}-log`);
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
