import { expect, type Page, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { unique } from "./clients";
import { openAs } from "./people";

const SALES = /^Sales Companies/;
const PRESALES = /^Pre-sales/;

/** Leaves the person on the list. */
async function add(page: Page, name: string) {
	await page.getByRole("button", { name: "New prospect" }).click();
	const form = page.getByRole("dialog", { name: "New prospect" });
	await form.getByLabel("Company").fill(name);
	await form.getByLabel("Hot or cold").selectOption("Hot");
	await form.getByRole("button", { name: "Add prospect" }).click();
	await expect(form).toHaveCount(0);
}

const open = async (page: Page, name: string) => {
	await page.getByRole("searchbox").fill(name);
	await page.getByRole("link", { name, exact: true }).click();
	await expect(page.getByRole("heading", { name, level: 1 })).toBeVisible();
};

test("pre-sales finds a company, and sales adds it to the CRM", async ({ browser }) => {
	test.setTimeout(60_000);
	const [finder, seller] = await Promise.all([
		openAs(browser, PRESALES, "/prospects"),
		openAs(browser, SALES, "/prospects"),
	]);
	const name = unique();
	await finder.getByRole("button", { name: "New prospect" }).click();
	const form = finder.getByRole("dialog", { name: "New prospect" });
	await form.getByLabel("Company").fill(name);
	await form.getByLabel("Website").fill("javascript:alert(1)");
	await form.getByRole("button", { name: "Add prospect" }).click();
	await expect(form.getByLabel("Website")).toHaveAttribute("aria-invalid", "true");
	await form.getByLabel("Website").fill("oak.example");
	await form.getByRole("button", { name: "Add prospect" }).click();
	// Nobody guesses for the person whether it is hot.
	await expect(form.getByLabel("Hot or cold")).toBeFocused();
	await form.getByLabel("Hot or cold").selectOption("Hot");
	await form.getByRole("button", { name: "Add prospect" }).click();
	await expect(form).toHaveCount(0);
	await open(finder, name);
	for (const step of ["Take", "Reject", "Add to companies"]) {
		await expect(finder.getByRole("button", { name: step })).toHaveCount(0);
	}
	await expect(finder.getByRole("region", { name: "Similar companies" })).toHaveCount(0);

	await expect(seller.getByRole("button", { name: "New prospect" })).toHaveCount(0);
	await open(seller, name);
	await expect(seller.getByRole("link", { name: "oak.example" })).toHaveAttribute(
		"href",
		"https://oak.example",
	);
	await seller.getByRole("button", { name: "Take" }).click();
	await seller.getByRole("button", { name: "Add to companies" }).click();
	const company = seller.getByRole("dialog", { name: "Add to companies" });
	await expect(company.getByLabel("Name")).toHaveValue(name);
	await expect(company.getByLabel("Website")).toHaveValue("https://oak.example");
	await company.getByLabel("Email").fill("nobody");
	await company.getByRole("button", { name: "Add company" }).click();
	await expect(company.getByLabel("Email")).toHaveAttribute("aria-invalid", "true");
	await company.getByLabel("Email").fill("office@oak.example");
	await company.getByRole("button", { name: "Add company" }).click();

	await expect(seller).toHaveURL(/\/companies\//);
	const details = seller.getByRole("region", { name: "Details" });
	await expect(details).toContainText("office@oak.example");
	await expect(details.getByRole("link", { name: "oak.example", exact: true })).toBeVisible();
	await expect(seller.getByRole("dialog")).toHaveCount(0);
	// A change of something else keeps the website.
	await seller.getByRole("button", { name: "Change" }).click();
	await seller.getByRole("dialog").getByLabel("Phone").fill("123");
	await seller.getByRole("button", { name: "Save" }).click();
	await expect(details).toContainText("123");
	await expect(details).toContainText("oak.example");

	await finder.reload();
	await expect(finder.getByText("In the CRM", { exact: true })).toBeVisible();
	await expect(finder.getByRole("link", { name: "Open the company" })).toHaveCount(0);
	await finder.getByRole("button", { name: "History" }).click();
	const changes = finder.getByRole("dialog").getByRole("list", { name: "Changes" });
	await expect(changes).toContainText("Taken by");
	await expect(changes).not.toContainText("Unknown");
});

test("whoever was slower learns who was faster", async ({ browser }) => {
	test.setTimeout(60_000);
	const [finder, first, second] = await Promise.all([
		openAs(browser, PRESALES, "/prospects"),
		openAs(browser, SALES, "/prospects"),
		openAs(browser, SALES, "/prospects"),
	]);
	const name = unique();
	await add(finder, name);
	await Promise.all([open(first, name), open(second, name)]);
	await first.getByRole("button", { name: "Take" }).click();
	await expect(first.getByRole("button", { name: "Release" })).toBeVisible();

	await second.getByRole("button", { name: "Take" }).click();
	await expect(second.getByRole("alert")).toContainText("has already taken this prospect.");
	await expect(second.getByRole("button", { name: "Take" })).toHaveCount(0);

	await first.getByRole("button", { name: "Reject" }).click();
	const reject = first.getByRole("dialog", { name: "Reject prospect" });
	await reject.getByLabel("Why").fill("No budget this year");
	await reject.getByRole("button", { name: "Reject" }).click();
	await expect(first.getByRole("region", { name: "Why it was rejected" })).toContainText(
		"No budget this year",
	);

	// It is off the list until somebody asks for rejected ones.
	await second.goto(`/prospects?search=${encodeURIComponent(name)}`);
	await expect(second.getByText("No prospects match these filters.")).toBeVisible();
	await second.getByLabel("Status").selectOption("Rejected");
	await second.getByRole("link", { name }).click();
	await second.getByRole("button", { name: "Restore" }).click();
	await expect(second.getByRole("button", { name: "Take" })).toBeVisible();
});

test("a manager gives a prospect to somebody, and links it to a company", async ({ browser }) => {
	test.setTimeout(60_000);
	const [finder, manager] = await Promise.all([
		openAs(browser, PRESALES, "/prospects"),
		openAs(browser, "Sales manager", "/companies"),
	]);
	const name = unique();
	await manager.getByRole("button", { name: "New company" }).click();
	await manager.getByRole("dialog").getByLabel("Name").fill(`${name} Poland`);
	await manager.getByRole("button", { name: "Add company" }).click();
	await expect(manager.getByRole("heading", { name: `${name} Poland`, level: 1 })).toBeVisible();
	await add(finder, name);
	await manager.goto("/prospects");
	await open(manager, name);
	await expect(manager.getByRole("list", { name: "Similar companies" })).toContainText(
		`${name} Poland`,
	);
	await manager.getByRole("button", { name: "Assign" }).click();
	const assign = manager.getByRole("dialog", { name: "Assign prospect" });
	await assign.getByLabel("Sales person").selectOption({ index: 1 });
	await assign.getByRole("button", { name: "Assign" }).click();
	await expect(manager.getByText("Taken", { exact: true })).toBeVisible();

	for (const [device, viewport] of DEVICES) {
		await manager.setViewportSize(viewport);
		await check(manager, `prospect-${device}`);
	}
	await manager.setViewportSize(DEVICES[0][1]);
	await manager.getByRole("button", { name: "Link to a company" }).click();
	await manager.getByRole("combobox", { name: "Company" }).fill(name);
	await manager.getByRole("option", { name: `${name} Poland` }).click();
	await manager.getByRole("button", { name: "Link", exact: true }).click();
	await expect(manager.getByRole("heading", { name: `${name} Poland`, level: 1 })).toBeVisible();

	for (const [device, viewport] of DEVICES) {
		await finder.setViewportSize(viewport);
		await finder.goto("/prospects?status=all");
		await expect(finder.getByRole("link", { name, exact: true })).toBeVisible();
		await check(finder, `prospects-${device}`);
		await finder.getByRole("button", { name: "New prospect" }).click();
		await check(finder, `prospect-new-${device}`);
	}
});
