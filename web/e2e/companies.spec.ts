import { expect, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { openAs } from "./people";

/** A name that no other run has used. */
const unique = () => `E2E ${crypto.randomUUID().slice(0, 13)}`;

test("a sales person adds a company, corrects it and finds it", async ({ browser }) => {
	const page = await openAs(browser, "Sales manager", "/companies");
	const name = unique();
	await page.getByRole("button", { name: "New company" }).click();
	const form = page.getByRole("dialog", { name: "New company" });
	await form.getByLabel("Name").fill(name);
	await form.getByLabel("Tax number").fill("1234567890");
	await form.getByRole("button", { name: "Add company" }).click();

	// The refusal of the database stands at its field.
	await expect(form.getByLabel("Tax number")).toHaveAttribute("aria-invalid", "true");
	await expect(form.getByLabel("Tax number")).toBeFocused();
	await form.getByLabel("Tax number").fill("");
	await form.getByLabel("Employees").selectOption({ label: "11–50" });
	await form.getByRole("button", { name: "Add company" }).click();

	await expect(page.getByRole("heading", { name, level: 1 })).toBeVisible();
	await expect(page.getByRole("region", { name: "Details" })).toContainText("Poland");
	await page.getByRole("button", { name: "Change" }).click();
	await page.getByRole("dialog").getByLabel("Address").fill("Long Street 5");
	await page.getByRole("button", { name: "Save" }).click();
	await expect(page.getByRole("region", { name: "Details" })).toContainText("Long Street 5");

	await page
		.getByRole("navigation", { name: "Path" })
		.getByRole("link", { name: "Companies" })
		.click();
	await page.getByRole("searchbox").fill(name.toLowerCase());
	await expect(page).toHaveURL(/search=/);
	await expect(page.getByRole("table", { name: "Companies" }).getByRole("row")).toHaveCount(2);
	await page.getByRole("button", { name: "Count all" }).click();
	await expect(page.getByText("of 1", { exact: true })).toBeVisible();
	await page.getByRole("link", { name }).click();
	await page.goBack();
	await expect(page.getByRole("searchbox")).toHaveValue(name.toLowerCase());
});

test("contacts of a company can be added, changed and deleted", async ({ browser }) => {
	const page = await openAs(browser, "Sales manager", "/companies");
	await page.getByRole("button", { name: "New company" }).click();
	await page.getByRole("dialog").getByLabel("Name").fill(unique());
	await page.getByRole("button", { name: "Add company" }).click();
	const contacts = page.getByRole("region", { name: "Contacts" });
	await expect(contacts).toContainText("Nobody has been added yet.");

	await contacts.getByRole("button", { name: "New contact" }).click();
	await page.getByRole("dialog").getByLabel("Name").fill("Jan Test");
	await page.getByRole("dialog").getByLabel("Phone").fill("+48 600 100 200");
	await page.getByRole("button", { name: "Add contact" }).click();
	await expect(contacts.getByRole("link", { name: "+48 600 100 200" })).toBeVisible();

	await contacts.getByRole("button", { name: "Actions for Jan Test" }).click();
	await page.getByRole("menuitem", { name: "Change" }).click();
	await page.getByRole("dialog").getByLabel("Position").fill("Owner");
	await page.getByRole("button", { name: "Save" }).click();
	await expect(contacts.getByRole("row", { name: /Jan Test/ })).toContainText("Owner");

	await contacts.getByRole("button", { name: "Actions for Jan Test" }).click();
	await page.getByRole("menuitem", { name: "Delete" }).click();
	await page.getByRole("alertdialog").getByRole("button", { name: "Delete" }).click();
	await expect(contacts).toContainText("Nobody has been added yet.");
});

test("typed text survives when somebody else saved first", async ({ browser }) => {
	const page = await openAs(browser, "Sales manager", "/companies");
	await page.getByRole("button", { name: "New company" }).click();
	await page.getByRole("dialog").getByLabel("Name").fill(unique());
	await page.getByRole("button", { name: "Add company" }).click();
	await expect(page.getByRole("region", { name: "Details" })).toBeVisible();
	const other = await page.context().newPage();
	await other.goto(page.url());

	await page.getByRole("button", { name: "Change" }).click();
	const form = page.getByRole("dialog", { name: "Change company" });
	await form.getByLabel("Address").fill("Mine");
	await other.getByRole("button", { name: "Change" }).click();
	await other.getByRole("dialog").getByLabel("Address").fill("Theirs");
	await other.getByRole("button", { name: "Save" }).click();
	await expect(other.getByRole("region", { name: "Details" })).toContainText("Theirs");

	await form.getByRole("button", { name: "Save" }).click();
	await expect(form).toContainText("Someone changed this in the meantime.");
	await expect(form.getByLabel("Address")).toHaveValue("Mine");
	await form.getByRole("button", { name: "Load current data" }).click();
	await expect(form.getByLabel("Address")).toHaveValue("Theirs");
	await form.getByLabel("Address").fill("Agreed");
	await form.getByRole("button", { name: "Save" }).click();
	await expect(page.getByRole("region", { name: "Details" })).toContainText("Agreed");
});

test("a free company is taken, and then it is not for others", async ({ browser }) => {
	const page = await openAs(browser, /^Sales Companies/, "/companies");
	const other = await openAs(browser, /^Sales Companies/, "/companies");
	const name = unique();
	await page.getByRole("button", { name: "New company" }).click();
	const form = page.getByRole("dialog", { name: "New company" });
	await form.getByLabel("Name").fill(name);
	await expect(form.getByLabel("Responsible").locator("option:checked")).toHaveText(/^Person /);
	await form.getByLabel("Responsible").selectOption({ label: "Nobody" });
	await form.getByRole("button", { name: "Add company" }).click();
	const details = page.getByRole("region", { name: "Details" });
	await expect(details).toContainText("Nobody");
	const address = page.url();
	const lists = (who: typeof page, responsible: string) =>
		who.goto(`/companies?responsible=${responsible}&search=${encodeURIComponent(name)}`);

	await lists(page, "none");
	await page.getByRole("link", { name }).click();
	await page.getByRole("button", { name: "Take" }).click();
	await expect(page.getByRole("button", { name: "Release" })).toBeVisible();
	await expect(details).toContainText("Person ");
	await lists(page, "none");
	await expect(page.getByText("No companies match these filters.")).toBeVisible();
	await page.getByLabel("Responsible").selectOption({ label: "My companies" });
	await expect(page.getByRole("link", { name })).toBeVisible();

	await lists(other, "me");
	await expect(other.getByText("No companies match these filters.")).toBeVisible();
	await other.goto(address);
	await expect(other.getByRole("button", { name: "Change" })).toBeVisible();
	await expect(other.getByRole("button", { name: /^(Take|Release|Assign)$/ })).toHaveCount(0);

	await page.getByRole("link", { name }).click();
	await page.getByRole("button", { name: "Release" }).click();
	await expect(details).toContainText("Nobody");
});

test("a manager gives a company to somebody and takes it back", async ({ browser }) => {
	const page = await openAs(browser, "Sales manager", "/companies");
	await page.getByRole("button", { name: "New company" }).click();
	await page.getByRole("dialog").getByLabel("Name").fill(unique());
	await page.getByRole("button", { name: "Add company" }).click();
	const details = page.getByRole("region", { name: "Details" });
	await expect(details).toContainText("Person ");
	for (const [label, shown] of [
		["Nobody", "Nobody"],
		[/^Person /, "Person "],
	] as const) {
		await page.getByRole("button", { name: "Assign" }).click();
		const form = page.getByRole("dialog", { name: "Responsible person" });
		const option = form.getByRole("option", { name: label }).first();
		await form.getByLabel("Responsible").selectOption(await option.getAttribute("value"));
		await form.getByRole("button", { name: "Save" }).click();
		await expect(form).toHaveCount(0);
		await expect(details).toContainText(shown);
	}
});

test("without the right role there are no companies", async ({ browser }) => {
	const page = await openAs(browser, "Delivery", "/companies");
	await expect(page.getByText("You have no access to this page")).toBeVisible();
	await expect(page.getByRole("main")).toContainText("crm.view");
	await expect(page.getByRole("main")).toContainText("Sales, Sales manager");
	await expect(page.getByRole("link", { name: "Companies no access" })).toBeVisible();
	for (const [device, size] of DEVICES) {
		await page.setViewportSize(size);
		await check(page, `${device}-no-access`);
	}
});

test("the pages of companies are accessible", async ({ browser }) => {
	const page = await openAs(browser, "Sales manager", "/companies");
	for (const [device, size] of DEVICES) {
		await page.setViewportSize(size);
		await page.goto("/companies");
		await expect(page.getByRole("link", { name: /^Count|\w/ }).first()).toBeVisible();
		await expect(page.getByRole("button", { name: "Count all" })).toBeVisible();
		await check(page, `${device}-companies`);
		// Of the sample data, so there are people in it.
		await page.goto("/companies?sort=clientSince&desc=true");
		await page
			.getByRole(device === "phone" ? "list" : "table", { name: "Companies" })
			.getByRole("link")
			.first()
			.click();
		await expect(page.getByRole("region", { name: "Contacts" })).toBeVisible();
		await expect(page.getByRole("status").filter({ hasText: /./ })).toHaveCount(0);
		await check(page, `${device}-company`);
		await page.getByRole("button", { name: "Change", exact: true }).click();
		await expect(page.getByRole("dialog")).toBeVisible();
		await check(page, `${device}-company-change`);
	}
});
