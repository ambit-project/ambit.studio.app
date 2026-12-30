import { expect, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { addLead } from "./newLead";
import { openAs } from "./people";

const SALES = /^Sales Companies/;

test("choose a company, log a call, plan what is next", async ({ browser }) => {
	const page = await openAs(browser, SALES, "/sales-desk");
	const today = page.getByText(/^Today: /);
	const leads = page.getByRole("table", { name: "Open leads" }).locator("tbody tr");
	const column = page.getByRole("region", { name: "Company", exact: true });
	const search = page.getByRole("combobox", { name: "Find a company" });
	const choices = page.getByRole("option");
	await expect(page.getByText("Everything is done.")).toBeVisible();
	await expect(page.getByText("There are no open leads here.")).toBeVisible();
	await expect(today).toHaveText("Today: 0 calls · 0 e-mails · 0 meetings");

	const first = await addLead(page);
	const second = await addLead(page);
	await page.getByRole("link", { name: "Sales desk" }).click();
	await expect(leads).toHaveCount(2);
	await expect(page.getByRole("tab")).toHaveText(["Leads", "Actions"]);

	await search.fill(first);
	await page.getByRole("option", { name: first }).click();
	await expect(page).toHaveURL(/company=/);
	await expect(search).toHaveCount(0);
	await expect(column).toContainText(first);
	await expect(leads).toHaveCount(1);
	const bar = page.getByRole("region", { name: first });

	// Without a mouse from here to the saved call. The only open lead is already chosen.
	await expect(bar.getByRole("button", { name: "Log call" })).toBeFocused();
	await page.keyboard.press("Enter");
	const window = page.getByRole("dialog", { name: `Log call: ${first}` });
	await expect(window.getByLabel("Comment")).toBeFocused();
	await expect(window.getByLabel("Lead").locator("option:checked")).toHaveText("Cloud");
	await page.keyboard.type("Wants an offer");
	await page.keyboard.press("Enter");
	await expect(page.getByText(`Call logged: ${first}.`)).toBeVisible();
	await expect(today).toHaveText("Today: 1 call · 0 e-mails · 0 meetings");

	await page.getByRole("button", { name: "Plan next step" }).click();
	const plan = page.getByRole("dialog", { name: "New task" });
	await plan.getByLabel("Title").fill("Send the offer");
	await plan.getByLabel("Starts", { exact: true }).fill("5 Jan 2026");
	await plan.getByRole("button", { name: "Add task" }).click();
	await expect(plan).toHaveCount(0);
	await expect(page.getByRole("list", { name: "My tasks" })).toContainText("Send the offer");

	await page.getByRole("tab", { name: "Actions" }).click();
	await expect(page).toHaveURL(/tab=actions/);
	const actions = page.getByRole("list", { name: "Actions" });
	await expect(actions).toContainText("Wants an offer");
	await page.getByRole("tab", { name: "Contacts" }).click();
	await expect(page.getByText("Nobody has been added yet.")).toBeVisible();
	await page.getByRole("tab", { name: "Notes" }).click();
	await expect(page.getByText("There are no notes yet.")).toBeVisible();

	// All companies have no notes, so there are the leads again.
	await page.getByRole("button", { name: "Show all" }).click();
	await expect(page).not.toHaveURL(/company=/);
	await expect(page.getByRole("tab", { name: "Leads" })).toHaveAttribute("aria-selected", "true");
	await expect(leads).toHaveCount(2);

	// From the menu of a lead, without choosing its company first.
	const menu = page.getByRole("button", { name: `Actions for Cloud, ${second}` });
	const mail = page.getByRole("dialog", { name: `Log e-mail: Cloud, ${second}` });
	await menu.click();
	await page.getByRole("menuitem", { name: "Log e-mail" }).click();
	await mail.getByLabel("When", { exact: true }).fill("5 Jan 2026");
	await mail.getByRole("button", { name: "Log e-mail" }).click();
	await expect(mail).toContainText("Enter a time from the last 7 days.");
	await mail.getByRole("button", { name: "Cancel" }).click();
	await page.getByRole("alertdialog").getByRole("button", { name: "Discard" }).click();
	await menu.click();
	await page.getByRole("menuitem", { name: "Log e-mail" }).click();
	await mail.getByRole("button", { name: "Log e-mail" }).click();
	await expect(today).toHaveText("Today: 1 call · 1 e-mail · 0 meetings");

	// Suggestions before anything is typed: the last ones of this person, and then the newest.
	await search.click();
	await expect(choices).toHaveCount(25);
	await expect(choices.nth(0)).toContainText(second);
	await expect(choices.nth(1)).toContainText(first);
	await choices.nth(1).click();
	await expect(column).toContainText(first);
	// Another one, only with the keyboard.
	await column.getByRole("button", { name: "Change" }).click();
	await expect(search).toBeFocused();
	await expect(choices).toHaveCount(25);
	// The open list covers the button, so it is closed first.
	await page.keyboard.press("Escape");
	await expect(choices).toHaveCount(0);
	await column.getByRole("button", { name: "Cancel" }).click();
	await expect(column).toContainText(first);
	await column.getByRole("button", { name: "Change" }).click();
	await page.keyboard.type(second);
	await expect(choices).toHaveCount(1);
	await page.keyboard.press("Enter");
	await expect(column).toContainText(second);
	await expect(leads).toHaveCount(1);
	await column.getByRole("button", { name: "Show all" }).click();
	await expect(leads).toHaveCount(2);

	await menu.click();
	await page.getByRole("menuitem", { name: "Move to Offer" }).click();
	await expect(leads.filter({ hasText: second })).toContainText("Offer");
});

test("tasks are of a day or of a week, and a follow-up says how it was done", async ({
	browser,
}) => {
	const page = await openAs(browser, SALES, "/sales-desk");
	await addLead(page);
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

	await page.getByRole("link", { name: "Sales desk" }).click();
	const tasks = page.getByRole("list", { name: "My tasks" }).getByRole("listitem");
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
	await expect(tasks).toHaveCount(1);
	await expect(page.getByText(/^Today: /)).toHaveText("Today: 0 calls · 0 e-mails · 1 meeting");
});

test("the desk works on each device", async ({ browser }) => {
	test.setTimeout(60_000);
	const page = await openAs(browser, "Sales manager", "/sales-desk");
	const sizes = [...DEVICES, ["wide", { width: 1440, height: 900 }]] as const;
	for (const [device, size] of sizes) {
		await page.setViewportSize(size);
		await page.goto("/sales-desk?tasks=week");
		await expect(page.getByRole("link", { name: "Backup and monitoring" }).first()).toBeVisible();
		await check(page, `${device}-desk`);
		await page.getByRole("combobox", { name: "Find a company" }).click();
		await expect(page.getByRole("option")).toHaveCount(25);
		// While the choices are open, the library hides the rest of the page from screen readers, also its heading.
		await check(
			page,
			`${device}-desk-choices`,
			"region",
			"page-has-heading-one",
			"aria-hidden-focus",
		);
		await page.getByRole("option").first().click();
		for (const tab of ["Actions", "Contacts", "Notes"]) {
			await page.getByRole("tab", { name: tab }).click();
			await expect(page.getByRole("tabpanel").getByRole("heading", { name: tab })).toBeVisible();
			await check(page, `${device}-desk-${tab.toLowerCase()}`);
		}
		await page.getByRole("button", { name: "Log meeting" }).click();
		await expect(page.getByRole("dialog").getByLabel("When", { exact: true })).toBeVisible();
		await check(page, `${device}-desk-log`);
	}
});
