import { expect, type Locator, type Page, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { openAs } from "./people";

const SALES = /^Sales Companies/;
const unique = () => `E2E ${crypto.randomUUID().slice(0, 13)}`;

/** A day of the present month, which is always on the calendar. As in the field of a form. */
function moment(day: number, time: string) {
	const now = new Date();
	const month = String(now.getMonth() + 1).padStart(2, "0");
	return `${now.getFullYear()}-${month}-${String(day).padStart(2, "0")}T${time}`;
}

/** Types a day and a time next to each other. */
async function fillMoment(form: Locator, label: string, value: string) {
	const [day = "", time = ""] = value.split("T");
	await form.getByLabel(label, { exact: true }).fill(day);
	await form.getByLabel(`${label}, time`).fill(time);
}

/** What a day looks like in its field. */
const dayText = (value: string) =>
	new Date(value).toLocaleDateString("en-US", { day: "numeric" }) +
	new Date(value).toLocaleDateString("en-US", { month: "short" }).padStart(4) +
	` ${value.slice(0, 4)}`;

async function addTask(page: Page, title: string, starts: string) {
	await page.getByRole("button", { name: "New task" }).click();
	const form = page.getByRole("dialog", { name: "New task" });
	await form.getByLabel("Title").fill(title);
	await fillMoment(form, "Starts", starts);
	await form.getByRole("button", { name: "Add task" }).click();
	await expect(form).toHaveCount(0);
}

test("a task is planned from a day, changed, and done", async ({ browser }) => {
	const page = await openAs(browser, SALES, "/calendar");
	const grid = page.getByRole("table");
	const day = grid.locator(`[data-day="${moment(15, "").slice(0, 10)}"]`);
	await day.click();
	const form = page.getByRole("dialog", { name: "New task" });
	await expect(form.getByLabel("Starts", { exact: true })).toHaveValue(
		dayText(moment(15, "09:00")),
	);
	await expect(form.getByLabel("Starts, time")).toHaveValue("09:00");
	// A sales person plans only their own work.
	await expect(form.getByLabel("Person")).toHaveCount(0);
	await form.getByRole("button", { name: "Add task" }).click();
	await expect(form.getByLabel("Title")).toHaveAccessibleDescription("Enter a title.");
	await form.getByLabel("Title").fill("Call the bank");
	await form.getByLabel("Kind").selectOption("Call");
	await fillMoment(form, "Ends", moment(15, "08:00"));
	await form.getByRole("button", { name: "Add task" }).click();
	await expect(form.getByLabel("Ends", { exact: true })).toHaveAccessibleDescription(
		/cannot be before/,
	);
	await fillMoment(form, "Ends", moment(15, "09:30"));
	await form.getByRole("button", { name: "Add task" }).click();
	await expect(form).toHaveCount(0);
	await expect(day).toBeFocused();

	const entry = grid.getByRole("button", { name: /Call the bank/ });
	await entry.click();
	const shown = page.getByRole("dialog", { name: "Call the bank" });
	await expect(shown).toContainText("09:00 – 09:30");
	await shown.getByRole("button", { name: "Change" }).click();
	const change = page.getByRole("dialog", { name: "Change task" });
	await expect(change.getByLabel("Ends, time")).toHaveValue("09:30");
	await change.getByLabel("Title").fill("Visit the bank");
	await change.getByRole("button", { name: "Save" }).click();

	await grid.getByRole("button", { name: /Visit the bank/ }).click();
	await page.getByRole("dialog").getByRole("button", { name: "Done" }).click();
	await grid.getByRole("button", { name: /Visit the bank.*done/ }).click();
	// What is done stays as it was.
	const done = page.getByRole("dialog", { name: "Visit the bank" });
	await expect(done.getByRole("term").filter({ hasText: "Done" })).toBeVisible();
	await expect(done.getByRole("button", { name: "Change" })).toHaveCount(0);
});

test("a day and a time are chosen or typed", async ({ browser }) => {
	const page = await openAs(browser, SALES, "/calendar?view=week&day=2027-02-10");
	await page.locator('[data-day="2027-02-10"]').click();
	const form = page.getByRole("dialog", { name: "New task" });
	const day = form.getByLabel("Starts", { exact: true });
	const time = form.getByLabel("Starts, time");
	await form.getByLabel("Title").fill("Workshop");

	await form.getByRole("button", { name: "Open calendar: Starts" }).click();
	await expect(page.getByRole("button", { name: "10 February 2027" })).toBeFocused();
	await page.keyboard.press("ArrowRight");
	await page.keyboard.press("Enter");
	await expect(day).toHaveValue("11 Feb 2027");

	await form.getByRole("button", { name: "Choose a time: Starts" }).click();
	const clock = page.getByRole("dialog", { name: "Time" });
	await expect(clock.getByRole("group", { name: "Minutes" }).getByRole("button")).toHaveText([
		":00",
		":10",
		":20",
		":30",
		":40",
		":50",
	]);
	await clock.getByRole("button", { name: "14", exact: true }).click();
	await clock.getByRole("button", { name: ":20" }).click();
	await expect(clock).toHaveCount(0);
	await expect(time).toHaveValue("14:20");

	// Only a time: it ends on the day on which it starts.
	await form.getByLabel("Ends, time").fill("1505");
	await form.getByLabel("Title").focus();
	await expect(form.getByLabel("Ends", { exact: true })).toHaveValue("11 Feb 2027");
	await expect(form.getByLabel("Ends, time")).toHaveValue("15:05");

	await day.fill("31.02.2027");
	await form.getByRole("button", { name: "Add task" }).click();
	await expect(day).toBeFocused();
	await expect(day).toHaveAccessibleDescription("Enter a day like 30 Dec 2026.");
	await day.fill("12.2.27");
	await expect(day).toHaveAccessibleDescription("");
	await form.getByRole("button", { name: "Clear: Ends" }).click();
	await form.getByRole("button", { name: "Add task" }).click();
	await page.getByRole("button", { name: /Workshop/ }).click();
	await expect(page.getByRole("dialog", { name: "Workshop" })).toContainText("12/02/2027, 14:20");
});

test("arrows walk between days, and the period is in the address", async ({ browser }) => {
	const page = await openAs(browser, SALES, "/calendar?day=2026-12-10");
	await expect(page.getByRole("table", { name: "December 2026" })).toBeVisible();
	await page.locator('[data-day="2026-11-30"]').focus();
	await page.keyboard.press("ArrowDown");
	await page.keyboard.press("ArrowRight");
	await expect(page.locator('[data-day="2026-12-08"]')).toBeFocused();
	await page.getByRole("button", { name: "Next month" }).click();
	await expect(page.getByRole("table", { name: "January 2027" })).toBeVisible();
	await page.getByRole("button", { name: "Week" }).click();
	await expect(page).toHaveURL(/view=week/);
	await expect(page.getByRole("table", { name: "28 Dec 2026 – 3 Jan 2027" })).toBeVisible();
	await page.goBack();
	await expect(page.getByRole("table", { name: "January 2027" })).toBeVisible();
	await page.getByRole("button", { name: "Today" }).click();
	await expect(page).toHaveURL("/calendar");
});

test("what is late waits above the calendar, and can be deleted", async ({ browser }) => {
	const page = await openAs(browser, SALES, "/calendar");
	for (const title of ["First", "Second", "Third", "Fourth"]) {
		await addTask(page, title, "2026-01-05T10:00");
	}
	const list = page.getByRole("list", { name: "Overdue" });
	await page.getByText("Overdue (4)").click();
	await expect(list.getByRole("listitem")).toHaveCount(4);
	await list.getByRole("button", { name: "Done: Second" }).click();
	await expect(page.getByText("Overdue (3)")).toBeVisible();
	await expect(list).not.toContainText("Second");

	await list.getByRole("button", { name: "First", exact: true }).click();
	await page.getByRole("dialog", { name: "First" }).getByRole("button", { name: "Delete" }).click();
	await page.getByRole("alertdialog").getByRole("button", { name: "Delete" }).click();
	await expect(list).not.toContainText("First");
	await expect(page.getByRole("dialog")).toHaveCount(0);

	// Nothing is left for the list of a manager.
	await list.getByRole("button", { name: "Done: Third" }).click();
	await expect(page.getByText("Overdue (1)")).toBeVisible();
	await list.getByRole("button", { name: "Done: Fourth" }).click();
	await expect(page.getByText(/^Overdue/)).toHaveCount(0);
});

test("a follow-up is the next step of its lead", async ({ browser }) => {
	const page = await openAs(browser, "Sales manager", "/companies");
	const company = unique();
	// Managers see tasks of everybody, also from an earlier run.
	const ask = `Ask ${company}`;
	const send = `Send to ${company}`;
	await page.getByRole("button", { name: "New company" }).click();
	await page.getByRole("dialog").getByLabel("Name").fill(company);
	await page.getByRole("button", { name: "Add company" }).click();
	await expect(page.getByRole("heading", { name: company, level: 1 })).toBeVisible();
	await page.getByRole("button", { name: "New lead" }).click();
	const lead = page.getByRole("dialog", { name: "New lead" });
	await lead.getByLabel("Title").fill("Cloud");
	await lead.getByLabel("Net value").fill("500");
	await lead.getByRole("button", { name: "Add lead" }).click();

	const details = page.getByRole("region", { name: "Details" });
	await expect(details).toContainText("No next step");
	await page.getByRole("button", { name: "Plan next step" }).click();
	const plan = page.getByRole("dialog", { name: "Plan next step" });
	await expect(plan.getByLabel("Kind")).toHaveValue("follow_up");
	await plan.getByLabel("Title").fill(ask);
	await fillMoment(plan, "Starts", "2040-03-01T10:00");
	await plan.getByRole("button", { name: "Add task" }).click();
	await expect(details).toContainText("01/03/2040");

	// The same lead can be found from the calendar.
	await page.goto("/calendar?view=week&day=2040-03-01");
	await expect(page.getByRole("button", { name: ask })).toBeVisible();
	await page.getByRole("button", { name: "New task" }).click();
	const form = page.getByRole("dialog", { name: "New task" });
	await form.getByLabel("Title").fill(send);
	await fillMoment(form, "Starts", "2040-02-28T10:00");
	await form.getByRole("combobox", { name: "Lead" }).fill(company);
	await page.getByRole("option", { name: /Cloud/ }).click();
	await form.getByRole("button", { name: "Add task" }).click();
	await page.getByRole("button", { name: send }).click();
	await page.getByRole("dialog").getByRole("link", { name: "Cloud" }).click();
	await expect(details).toContainText("28/02/2040");

	const tasks = page.getByRole("region", { name: "Tasks" });
	await tasks.getByRole("button", { name: `Done: ${send}` }).click();
	await expect(details).toContainText("01/03/2040");
	await expect(tasks.getByText("Done (1)")).toBeVisible();
	await details.getByRole("link", { name: company }).click();
	await expect(page.getByRole("region", { name: "Tasks" })).toContainText(ask);
});

test("the calendar is accessible", async ({ browser }) => {
	test.setTimeout(60_000);
	const page = await openAs(browser, "Sales manager", "/calendar");
	for (const [device, size] of DEVICES) {
		await page.setViewportSize(size);
		for (const view of ["Month", "Week"]) {
			await page.goto("/calendar");
			await page.getByRole("button", { name: view, exact: true }).click();
			await expect(page.getByText(/^Overdue/)).toBeVisible();
			await expect(
				page
					.getByRole("button", { name: /Meeting/ })
					.locator("visible=true")
					.first(),
			).toBeVisible();
			await check(page, `${device}-calendar-${view.toLowerCase()}`);
		}
		await page.getByText(/^Overdue/).click();
		// A meeting of the team has no lead.
		await page
			.getByRole("list", { name: "Overdue" })
			.getByRole("listitem")
			.filter({ hasText: "Call about" })
			.first()
			.getByRole("button")
			.first()
			.click();
		const shown = page.getByRole("dialog");
		await expect(shown.getByRole("button", { name: "Change" })).toBeEnabled();
		await check(page, `${device}-task`);
		await shown.getByRole("link").last().click();
		await expect(
			page.getByRole("region", { name: "Tasks" }).getByRole("listitem").first(),
		).toBeVisible();
		await check(page, `${device}-lead-tasks`);
		await page.getByRole("button", { name: "Plan next step" }).click();
		await expect(page.getByRole("dialog").getByLabel("Person")).toBeVisible();
		await check(page, `${device}-task-new`);
		await page.getByRole("button", { name: "Open calendar: Starts" }).click();
		await expect(page.getByRole("dialog", { name: "Calendar" })).toBeVisible();
		await check(page, `${device}-pick-day`);
		await page.keyboard.press("Escape");
		await page.getByRole("button", { name: "Choose a time: Starts" }).click();
		await expect(page.getByRole("dialog", { name: "Time" })).toBeVisible();
		await check(page, `${device}-pick-time`);
	}
});
