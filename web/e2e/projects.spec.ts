import { type Browser, expect, type Page, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { openAs } from "./people";

/** A name that no other run has used. */
const unique = () => `E2E ${crypto.randomUUID().slice(0, 13)}`;

const DELIVERY = /^Delivery/;

/** Sales wins a lead of a new company, which makes it a client. Returns its name. */
async function winClient(browser: Browser) {
	const page = await openAs(browser, "Sales manager", "/companies");
	const name = unique();
	await page.getByRole("button", { name: "New company" }).click();
	await page.getByRole("dialog").getByLabel("Name").fill(name);
	await page.getByRole("button", { name: "Add company" }).click();
	await page.getByRole("button", { name: "New lead" }).click();
	const form = page.getByRole("dialog", { name: "New lead" });
	await form.getByLabel("Title").fill("Shop");
	await form.getByLabel("Net value").fill("5000");
	await form.getByRole("button", { name: "Add lead" }).click();
	await page.getByRole("button", { name: "Won" }).click();
	await page.getByRole("alertdialog").getByRole("button", { name: "Won" }).click();
	await expect(page.getByText("It will appear in projects shortly.")).toBeVisible();
	await page.context().close();
	return name;
}

/** Leaves the person on the page of the new project. */
async function addProject(page: Page, client: string) {
	const name = unique();
	await page.getByRole("button", { name: "New project" }).click();
	const form = page.getByRole("dialog", { name: "New project" });
	const choice = form.getByRole("combobox", { name: "Client" });
	// The copy of the client comes within seconds.
	await expect(async () => {
		await choice.fill("");
		await choice.fill(client);
		await expect(page.getByRole("option", { name: client })).toBeVisible({ timeout: 1500 });
	}).toPass({ timeout: 20_000 });
	await page.getByRole("option", { name: client }).click();
	await form.getByLabel("Name").fill(name);
	await form.getByLabel("Starts", { exact: true }).fill("1.2.2027");
	await form.getByLabel("Ends", { exact: true }).fill("1.1.2027");
	await form.getByRole("button", { name: "Add project" }).click();
	await expect(form.getByText("The end cannot be before the start.")).toBeVisible();
	await form.getByLabel("Ends", { exact: true }).fill("30.6.2099");
	await form.getByRole("button", { name: "Add project" }).click();
	await expect(page.getByRole("heading", { name, level: 1 })).toBeVisible();
	return name;
}

const act = async (page: Page, service: string, action: string) => {
	await page.getByRole("button", { name: `Actions for ${service}` }).click();
	await page.getByRole("menuitem", { name: action, exact: true }).click();
};

test("a won lead becomes a client, a project with a domain, and a renewal", async ({ browser }) => {
	test.setTimeout(60_000);
	const client = await winClient(browser);
	const page = await openAs(browser, DELIVERY, "/projects");
	const project = await addProject(page, client);
	const details = page.getByRole("region", { name: "Details" });
	await expect(details).toContainText(client);
	await expect(details).toContainText("30 Jun 2099");
	// Delivery does not look into the CRM.
	await expect(details.getByRole("link")).toHaveCount(0);

	const services = page.getByRole("region", { name: "Services" });
	await services.getByRole("button", { name: "New service" }).click();
	const form = page.getByRole("dialog", { name: "New service" });
	await expect(form.getByLabel("Domain", { exact: true })).toHaveCount(0);
	await form.getByLabel("Name").fill("Address of the shop");
	await form.getByLabel("Kind").selectOption("Domain");
	await form.getByLabel("Domain", { exact: true }).fill("https://shop.example.com");
	await form.getByLabel("Net price").fill("120");
	await form.getByLabel("Billing").selectOption("Yearly");
	await form.getByLabel("Paid until", { exact: true }).fill("29.2.2028");
	await form.getByRole("button", { name: "Add service" }).click();
	await expect(form.getByLabel("Domain", { exact: true })).toBeFocused();
	await form.getByLabel("Domain", { exact: true }).fill("Shop.Example.com");
	await form.getByRole("button", { name: "Add service" }).click();
	await expect(services).toContainText("shop.example.com");
	await expect(services).toContainText("120 PLN / year");

	await act(page, "Address of the shop", "Renew");
	const question = page.getByRole("alertdialog");
	await expect(question).toContainText("28 Feb 2029");
	await expect(question).toContainText("charged 120 PLN");
	await question.getByRole("button", { name: "Renew" }).click();
	await expect(services.getByRole("table")).toContainText("28 Feb 2029");
	const charges = page.getByRole("list", { name: "Charges" }).getByRole("listitem");
	await expect(charges).toHaveCount(2);
	await expect(charges.first()).toContainText("29 Feb 2028 – 28 Feb 2029");

	await page
		.getByRole("navigation", { name: "Path" })
		.getByRole("link", { name: "Projects" })
		.click();
	await page.getByRole("searchbox").fill(client.toLowerCase());
	const table = page.getByRole("table", { name: "Projects" });
	await expect(table.getByRole("row")).toHaveCount(2);
	await expect(table).toContainText("28 Feb 2029");
	await page.getByRole("button", { name: "Count all" }).click();
	await expect(page.getByText("of 1", { exact: true })).toBeVisible();
	await page.getByRole("link", { name: project }).click();
	await expect(page.getByRole("heading", { name: project, level: 1 })).toBeVisible();
});

test("a project is done only after its work is finished", async ({ browser }) => {
	test.setTimeout(60_000);
	const client = await winClient(browser);
	const page = await openAs(browser, DELIVERY, "/projects");
	await addProject(page, client);
	await page.getByRole("button", { name: "New service" }).click();
	const form = page.getByRole("dialog", { name: "New service" });
	await form.getByLabel("Name").fill("Coding");
	await form.getByLabel("Net price").fill("9000");
	await form.getByRole("button", { name: "Add service" }).click();
	await expect(form).toHaveCount(0);

	await page.getByRole("button", { name: "Start" }).click();
	const done = page.getByRole("button", { name: "Done" });
	const question = page.getByRole("alertdialog");
	await done.click();
	await question.getByRole("button", { name: "Done" }).click();
	await expect(page.getByRole("alert")).toContainText("Finish or cancel the services");

	await act(page, "Coding", "Finish");
	await question.getByRole("button", { name: "Finish" }).click();
	await expect(page.getByRole("button", { name: "Actions for Coding" })).toHaveCount(0);
	await expect(page.getByRole("list", { name: "Charges" })).toContainText("9,000 PLN");
	await done.click();
	await question.getByRole("button", { name: "Done" }).click();
	await expect(
		page.getByRole("list", { name: "History of statuses" }).getByRole("listitem"),
	).toHaveCount(3);
	for (const name of ["Change", "Done", "Cancel project", "New service"]) {
		await expect(page.getByRole("button", { name, exact: true })).toHaveCount(0);
	}

	await page.getByRole("button", { name: "History" }).click();
	await expect(page.getByRole("dialog").getByRole("list", { name: "Changes" })).toContainText(
		"Done",
	);
});

test("a sales manager only looks at projects, and a sales person has no access", async ({
	browser,
}) => {
	const [manager, seller] = await Promise.all([
		openAs(browser, "Sales manager", "/projects"),
		openAs(browser, /^Sales Companies/, "/companies"),
	]);
	await manager.getByRole("table", { name: "Projects" }).getByRole("link").first().click();
	await expect(manager.getByRole("list", { name: "History of statuses" })).toBeVisible();
	for (const name of ["Change", "Cancel project", "New service", /^Actions for/]) {
		await expect(manager.getByRole("button", { name })).toHaveCount(0);
	}
	await expect(seller.getByRole("link", { name: "Leads" })).toBeVisible();
	await seller.getByRole("link", { name: "Projects no access" }).click();
	await expect(seller.getByRole("main")).toContainText("delivery.view");
	// Looking is allowed, and renewing is not.
	await manager.getByRole("link", { name: "Renewals" }).click();
	await expect(manager.getByRole("table", { name: "Renewals" })).toBeVisible();
	await expect(manager.getByRole("button", { name: /^Renew/ })).toHaveCount(0);
});

test("the home page of delivery leads to what waits, and a renewal takes it off the list", async ({
	browser,
}) => {
	test.setTimeout(60_000);
	const client = await winClient(browser);
	const page = await openAs(browser, DELIVERY, "/");
	const mine = page.getByRole("list", { name: "Projects and renewals" });
	await expect(mine.getByRole("link", { name: "My open projects" })).toHaveText(
		"My open projects0",
	);
	await expect(page.getByText("You lead no open projects.")).toBeVisible();

	await page.getByRole("link", { name: "Projects", exact: true }).click();
	const project = await addProject(page, client);
	await page.getByRole("button", { name: "New service" }).click();
	const form = page.getByRole("dialog", { name: "New service" });
	await form.getByLabel("Name").fill("Hosting");
	await form.getByLabel("Kind").selectOption("Cloud");
	await form.getByLabel("Net price").fill("50");
	await form.getByLabel("Billing").selectOption("Yearly");
	await form.getByLabel("Paid until", { exact: true }).fill("1.2.2026");
	await form.getByRole("button", { name: "Add service" }).click();
	await expect(form).toHaveCount(0);

	await page.getByRole("link", { name: "Home" }).click();
	await expect(page.getByRole("list", { name: "My open projects" })).toContainText(project);
	const renew = page.getByRole("button", { name: `Renew Hosting, ${client}` });
	await expect(renew).toBeVisible();
	await mine.getByRole("link", { name: "My open projects" }).click();
	await expect(page.getByRole("table", { name: "Projects" }).getByRole("row")).toHaveCount(2);

	await page.getByRole("link", { name: "Renewals" }).click();
	await page.getByRole("button", { name: "14 days" }).click();
	await expect(page).toHaveURL(/days=14/);
	await renew.click();
	await page.getByRole("alertdialog").getByRole("button", { name: "Renew" }).click();
	await expect(page.getByText("Hosting is paid for until 1 Feb 2027.")).toBeVisible();

	await page.getByRole("link", { name: "Clients" }).click();
	await page.getByRole("searchbox").fill(client);
	await expect(page.getByRole("table", { name: "Clients" }).getByRole("row")).toHaveCount(2);
	await page.getByRole("button", { name: "Count all" }).click();
	await expect(page.getByText("of 1", { exact: true })).toBeVisible();
	await page.getByRole("link", { name: `1 project of ${client}` }).click();
	await expect(page.getByRole("link", { name: project })).toBeVisible();
	await page.getByRole("button", { name: `Projects of all clients, not only ${client}` }).click();
	await expect(page).not.toHaveURL(/client=/);
});

test("all monthly services of this month are renewed at once", async ({ browser }) => {
	test.setTimeout(60_000);
	const client = await winClient(browser);
	const page = await openAs(browser, DELIVERY, "/projects");
	await addProject(page, client);
	await page.getByRole("button", { name: "New service" }).click();
	const form = page.getByRole("dialog", { name: "New service" });
	await form.getByLabel("Name").fill("Backup");
	await form.getByLabel("Net price").fill("70");
	await form.getByLabel("Billing").selectOption("Monthly");
	await form.getByRole("button", { name: "Add service" }).click();
	await expect(form).toContainText("Enter until when it is paid for.");
	const today = new Date().toLocaleDateString("pl-PL");
	await form.getByLabel("Paid until", { exact: true }).fill(today);
	await form.getByLabel("Time until then").selectOption("Already paid for");
	await form.getByRole("button", { name: "Add service" }).click();
	await expect(form).toHaveCount(0);
	await expect(page.getByText("Nothing is charged yet.")).toBeVisible();
	const project = page.url();

	await page.getByRole("link", { name: "Renewals" }).click();
	await page.getByRole("button", { name: /^Renew monthly/ }).click();
	await page.getByRole("alertdialog").getByRole("button", { name: "Renew all" }).click();
	await expect(page.getByText(/^Renewed: \d+ monthly services?\.$/)).toBeVisible();
	await page.goto(project);
	await expect(page.getByRole("list", { name: "Charges" }).getByRole("listitem")).toHaveCount(1);
	await expect(page.getByRole("list", { name: "Charges" })).toContainText("70 PLN");
});

for (const [device, viewport] of DEVICES) {
	test(`projects are accessible on a ${device}`, async ({ browser }) => {
		const page = await openAs(browser, DELIVERY, "/projects");
		await page.setViewportSize(viewport);
		const list = page.getByRole(device === "phone" ? "list" : "table", { name: "Projects" });
		await expect(list).toBeVisible();
		await check(page, `projects-${device}`);
		// From the sample data: an open project that has a renewal.
		await page.goto("/projects?status=active&sort=nextRenewalOn");
		await list.getByRole("link").first().click();
		await expect(page.getByRole("button", { name: /^Actions for/ }).first()).toBeVisible();
		await expect(page.getByRole("list", { name: "History of statuses" })).toBeVisible();
		await check(page, `project-${device}`);
		await page.getByRole("button", { name: "New service" }).click();
		await page.getByRole("dialog").getByLabel("Kind").selectOption("Domain");
		await page.getByRole("dialog").getByLabel("Billing").selectOption("Yearly");
		await check(page, `project-service-${device}`);
		await page.goto("/renewals?days=365");
		await expect(page.getByRole("button", { name: /^Renew / }).first()).toBeVisible();
		await check(page, `renewals-${device}`);
		await page.goto("/clients");
		await expect(page.getByRole("button", { name: "Count all" })).toBeVisible();
		await check(page, `clients-${device}`);
		await page.goto("/");
		await expect(page.getByText("You lead no open projects.")).toBeVisible();
		await expect(page.getByRole("list", { name: "Projects and renewals" })).toBeVisible();
		await check(page, `delivery-home-${device}`);
	});
}
