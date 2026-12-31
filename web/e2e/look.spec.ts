import { readFile } from "node:fs/promises";
import { expect, type Page, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { addLead } from "./newLead";
import { openAs, signIn } from "./people";

const SALES = /^Sales Companies/;

/** The widest that a page gets, with its margins. See Page.tsx. */
const WIDEST = { card: 1120, narrow: 1280, list: 1696, wide: 2336 };
const FULL_HD = { width: 1920, height: 1080 };
const TWO_K = { width: 2560, height: 1440 };
const FOUR_K = { width: 3840, height: 2160 };

test("the page follows the system until somebody chooses, and the choice stays", async ({
	browser,
}) => {
	const page = await openAs(browser, SALES, "/");
	const html = page.locator("html");
	const dark = page.getByRole("switch", { name: "Dark theme" });
	await page.emulateMedia({ colorScheme: "dark" });
	await expect(html).toHaveClass(/dark/);
	await expect(dark).toBeChecked();
	await page.emulateMedia({ colorScheme: "light" });
	await expect(html).not.toHaveClass(/dark/);
	await dark.click();
	await expect(html).toHaveClass(/dark/);

	// Without the application itself there is only the small script in the head.
	await page.route("**/*", (route) =>
		route.request().resourceType() === "script" && !route.request().url().endsWith("/theme.js")
			? route.abort()
			: route.continue(),
	);
	await page.reload();
	await expect(html).toHaveClass(/dark/);
	await page.unroute("**/*");
	await page.reload();
	await dark.click();
	await expect(html).not.toHaveClass(/dark/);
});

test("the drawer with notifications leads to what is late", async ({ browser }) => {
	const page = await openAs(browser, SALES, "/");
	const drawer = page.getByRole("dialog", { name: "Notifications" });
	await page.getByRole("button", { name: "Notifications", exact: true }).click();
	await expect(drawer.getByText("Nothing is late.")).toBeVisible();
	await page.keyboard.press("Escape");
	await expect(drawer).toHaveCount(0);

	const company = await addLead(page);
	const bell = page.getByRole("button", { name: "Notifications, something is late" });
	for (const [device, size] of DEVICES) {
		await page.setViewportSize(size);
		await bell.click();
		await expect(drawer.getByRole("link")).toHaveCount(1);
		await check(page, `${device}-notifications`);
		await page.keyboard.press("Escape");
		await expect(drawer).toHaveCount(0);
	}
	await bell.click();
	await drawer.getByRole("link", { name: /Leads without a next step/ }).click();
	await expect(drawer).toHaveCount(0);
	await expect(page).toHaveURL(/view=list/);
	await expect(page.getByRole("list", { name: "Leads" })).toContainText(company);
});

test("rows can be selected and exported, and columns hidden", async ({ browser }) => {
	const page = await openAs(browser, SALES, "/");
	const company = await addLead(page);
	await page.goto(`/companies?search=${encodeURIComponent(company)}`);
	const table = page.getByRole("table", { name: "Companies" });
	await table.getByRole("checkbox", { name: `Select ${company}` }).check();
	await expect(page.getByText("1 of 1 selected")).toBeVisible();
	await check(page, "selected");
	const download = page.waitForEvent("download");
	await page.getByRole("button", { name: "Export CSV" }).click();
	const file = await (await download).path();
	expect(await readFile(file, "utf8")).toContain(company);

	await page.getByRole("button", { name: "Columns" }).click();
	await page.getByRole("menuitemcheckbox", { name: "Country" }).click();
	await page.keyboard.press("Escape");
	await expect(table.getByRole("columnheader", { name: "Country" })).toHaveCount(0);
	await page.reload();
	await expect(table.getByRole("columnheader", { name: "Industry" })).toBeVisible();
	await expect(table.getByRole("columnheader", { name: "Country" })).toHaveCount(0);

	await table.getByText(company).click({ button: "right" });
	await expect(page.getByRole("menuitem", { name: "Open in a new tab" })).toBeVisible();
	await page.getByRole("menuitem", { name: "Open", exact: true }).click();
	await expect(page.getByRole("heading", { name: company, level: 1 })).toBeVisible();
});

test("a narrow menu keeps its names", async ({ browser }) => {
	const page = await openAs(browser, SALES, "/");
	await page.getByRole("button", { name: "Narrow menu" }).click();
	await page.reload();
	const leads = page.getByRole("navigation", { name: "Main" }).getByRole("link", { name: "Leads" });
	await expect(page.getByRole("button", { name: "Narrow menu" })).toHaveAttribute(
		"aria-pressed",
		"true",
	);
	await check(page, "narrow-menu");
	await leads.click();
	await expect(page.getByRole("heading", { name: "Leads", level: 1 })).toBeVisible();
});

/** Every page on a 2K and a 4K screen, with the wide menu and with the narrow one. */
async function expectWidths(page: Page, pages: [string, string, keyof typeof WIDEST][]) {
	const menu = page.getByRole("button", { name: "Narrow menu" });
	for (const [address, title, widest] of pages) {
		await page.goto(address);
		await expect(page.getByRole("heading", { name: title, level: 1 })).toBeVisible();
		for (const pressed of ["false", "true"]) {
			await expect(menu).toHaveAttribute("aria-pressed", pressed);
			for (const size of [TWO_K, FOUR_K]) {
				await page.setViewportSize(size);
				await expect
					.poll(() => widthOf(page), { message: `${address} at ${size.width}, menu ${pressed}` })
					.toBe(WIDEST[widest]);
			}
			await menu.click();
		}
	}
}

const widthOf = async (page: Page) => (await page.getByRole("main").boundingBox())?.width;

test("no page of sales, delivery or billing grows without an end", async ({ browser }) => {
	test.setTimeout(60_000);
	const page = await openAs(browser, "Sales manager", "/");
	await expectWidths(page, [
		["/", "Hello", "narrow"],
		["/leads", "Leads", "wide"],
		["/leads?view=list", "Leads", "list"],
		["/calendar", "Calendar", "wide"],
		["/companies", "Companies", "list"],
		["/prospects", "Prospects", "list"],
		["/offers", "Offers", "list"],
		["/sales-desk", "Sales desk", "list"],
		["/sales-report", "Sales report", "narrow"],
		["/sales-activity", "Sales activity", "narrow"],
		["/clients", "Clients", "narrow"],
		["/projects", "Projects", "list"],
		["/renewals", "Renewals", "list"],
		["/marketing", "Requests", "list"],
		["/invoices", "Invoices", "list"],
		["/payments", "Payments", "narrow"],
		["/receivables", "Receivables", "card"],
		["/to-invoice", "To invoice", "card"],
		["/profile", "Person", "card"],
	]);
});

test("no page of the administrator grows without an end", async ({ page }) => {
	await page.goto("/");
	await signIn(page);
	await expect(page.getByRole("heading", { name: /^Hello/ })).toBeVisible();
	await expectWidths(page, [
		["/audit", "Change history", "list"],
		["/background-tasks", "Background tasks", "narrow"],
		["/accounts", "Accounts", "narrow"],
		["/api-keys", "API keys", "narrow"],
	]);
});

test("a list, the board and the calendar are in order on a 2K screen", async ({ browser }) => {
	test.setTimeout(40_000);
	const page = await openAs(browser, SALES, "/");
	const company = await addLead(page);
	const table = page.getByRole("table", { name: "Leads" });
	const rightOf = async (one: ReturnType<Page["locator"]>) => {
		const box = await one.boundingBox();
		return box && box.x + box.width;
	};
	await page.setViewportSize(FULL_HD);
	await page.goto("/leads?view=list");
	await expect(table).toContainText(company);
	expect(await widthOf(page)).toBe(WIDEST.list);

	await page.setViewportSize(TWO_K);
	await check(page, "2k-list");
	// The table is inside of a border of 1 px.
	const button = await rightOf(page.getByRole("button", { name: "New lead" }));
	expect(await rightOf(table)).toBe((button ?? 0) - 1);
	expect(await rightOf(page.getByRole("navigation", { name: "Pages" }))).toBe(button);

	const search = page.getByRole("searchbox");
	const before = await search.boundingBox();
	await page.getByRole("button", { name: "Board" }).click();
	await expect(page.getByRole("region", { name: "New" })).toContainText(company);
	expect(await widthOf(page)).toBe(WIDEST.wide);
	expect(await search.boundingBox()).toEqual(before);
	await check(page, "2k-board");

	await page.goto("/calendar");
	await expect(page.getByRole("table")).toBeVisible();
	await check(page, "2k-calendar");
});
