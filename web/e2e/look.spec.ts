import { readFile } from "node:fs/promises";
import { expect, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { addLead } from "./newLead";
import { openAs } from "./people";

const SALES = /^Sales Companies/;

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
