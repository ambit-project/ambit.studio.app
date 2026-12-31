import { type Browser, expect, type Page, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { DELIVERY, unique, winClient } from "./clients";
import { openAs, signIn } from "./people";

async function openAudit(browser: Browser, address = "/audit") {
	const page = await (await browser.newContext()).newPage();
	await page.goto(address);
	await signIn(page);
	await expect(page.getByRole("heading", { name: "Change history", level: 1 })).toBeVisible();
	return page;
}

const rowsOf = (page: Page) =>
	page.getByRole("table", { name: "Changes" }).getByRole("row").filter({ hasText: "Details" });

/** A contact that was changed many times and then removed. Returns its id. */
async function removeContact(browser: Browser, name: string) {
	const page = await openAs(browser, /^Sales Companies/, "/companies");
	const call = async (operation: string, data: object) => {
		const answer = await page.request.post(`/api/crm/${operation}`, {
			data,
			// As from a page of the system. The gateway refuses changes from elsewhere.
			headers: { Origin: new URL(page.url()).origin },
		});
		expect(answer.ok(), `${operation}: ${answer.status()}`).toBe(true);
		return answer.status() === 204 ? {} : answer.json();
	};
	const company = await call("company-create", { name });
	const { id } = await call("contact-create", { companyId: company.id, name });
	const one = await page.request.get(`/api/crm/contacts?companyId=${company.id}`);
	let { rowVersion } = (await one.json()).items[0];
	for (let i = 1; i <= 22; i++) {
		const change = { id, name, phone: `${100 + i}`, rowVersion };
		({ rowVersion } = await call("contact-update", change));
	}
	await call("contact-delete", { id, rowVersion });
	await page.context().close();
	return id as string;
}

test("a won lead shows what was changed together with it", async ({ browser }) => {
	test.setTimeout(60_000);
	const client = await winClient(browser);
	const page = await openAudit(browser);
	await page.getByLabel("What").selectOption("Company");
	await page.getByRole("combobox", { name: /^Change/ }).selectOption("Added");
	const added = rowsOf(page).filter({ hasText: client });
	await expect(added).toHaveCount(1);
	const seller = (await added.getByRole("cell").nth(2).textContent()) ?? "";
	await page.getByLabel("Person").selectOption(seller);
	await page.getByRole("combobox", { name: /^Change/ }).selectOption("Changed");
	await expect(rowsOf(page)).toHaveCount(1);
	await expect(rowsOf(page)).toContainText("Client since");

	const button = rowsOf(page).getByRole("button", { name: /^Details/ });
	await button.click();
	const window = page.getByRole("dialog");
	await expect(window).toContainText("Client since");
	await window.getByRole("tab", { name: "Whole operation" }).click();
	const together = window.getByRole("list", { name: "Changed together" });
	await expect(together.getByRole("listitem")).toHaveCount(2);
	await expect(together).toContainText("Won");
	await expect(together.getByRole("listitem").filter({ hasText: "This change" })).toHaveCount(1);
	await window.getByRole("tab", { name: "Full history" }).click();
	await expect(
		window.getByRole("list", { name: "Changes" }).getByRole("listitem").last(),
	).toContainText("added it");
	await page.keyboard.press("Escape");
	await expect(window).toHaveCount(0);
	await expect(button).toBeFocused();

	// The filters are in the address.
	await page.reload();
	await expect(rowsOf(page)).toHaveCount(1);
	await page.getByLabel("From", { exact: true }).fill("30.6.2099");
	await expect(page.getByText("No changes match these filters.")).toBeVisible();
	await page.getByRole("button", { name: "Clear filters" }).click();
	await expect(page.getByLabel("From", { exact: true })).toHaveValue("");
	await expect(rowsOf(page).nth(5)).toBeVisible();
});

test("a removed record still has its whole history", async ({ browser }) => {
	test.setTimeout(60_000);
	const name = unique();
	const id = await removeContact(browser, name);
	const page = await openAudit(browser);
	const search = page.getByRole("searchbox");
	await search.fill(id.slice(0, 8));
	await expect(page.getByText("This is not a whole id.")).toBeVisible();
	await search.fill(id);
	await expect(rowsOf(page)).toHaveCount(24);
	await expect(rowsOf(page).first()).toContainText("Removed");
	await rowsOf(page)
		.first()
		.getByRole("button", { name: /^Details/ })
		.click();
	const window = page.getByRole("dialog", { name: `Contact: ${name}` });
	await expect(window).toContainText("removed it");
	await window.getByRole("tab", { name: "Whole operation" }).click();
	await expect(window).toContainText("Nothing else was changed together with it.");

	let asked = 0;
	page.on("request", (request) => {
		asked += request.url().includes("/api/audit/changes?") ? 1 : 0;
	});
	await window.getByRole("tab", { name: "Full history" }).click();
	const changes = window.getByRole("list", { name: "Changes" }).getByRole("listitem");
	await expect(changes).toHaveCount(20);
	expect(asked).toBe(1);
	await window.getByRole("button", { name: "Show older changes" }).click();
	await expect(changes).toHaveCount(24);
	await expect(changes.last()).toContainText("added it");
	await expect(window.getByRole("button", { name: "Show older changes" })).toHaveCount(0);
});

test("the next page has other changes", async ({ browser }) => {
	const page = await openAudit(browser);
	await expect(rowsOf(page)).toHaveCount(50);
	await page.getByRole("button", { name: "Next" }).click();
	await expect(page).toHaveURL(/page=2/);
	await expect(page.getByRole("navigation", { name: "Pages" })).toContainText("51–100");
	await page.getByRole("button", { name: "Count all" }).click();
	await expect(page.getByRole("navigation", { name: "Pages" })).toContainText(/of [\d,]+/);
});

test("others have no such page", async ({ browser }) => {
	const page = await openAs(browser, DELIVERY, "/projects");
	await expect(page.getByRole("link", { name: "Projects" }).first()).toBeVisible();
	await expect(page.getByRole("link", { name: "Change history" })).toHaveCount(0);
	await page.goto("/audit");
	await expect(page.getByRole("main")).toContainText("audit.view");
	expect((await page.request.get("/api/audit/changes")).status()).toBe(403);
});

for (const [device, viewport] of DEVICES) {
	test(`the history is accessible on a ${device}`, async ({ browser }) => {
		test.setTimeout(60_000);
		await winClient(browser);
		const page = await openAudit(browser, "/audit?table=crm.leads&kind=changed");
		await page.setViewportSize(viewport);
		const list = page.getByRole(device === "phone" ? "list" : "table", { name: "Changes" });
		await expect(list.getByRole("button", { name: /^Details/ }).first()).toBeVisible();
		await check(page, `audit-${device}`);
		await list
			.getByRole("button", { name: /^Details/ })
			.first()
			.click();
		const window = page.getByRole("dialog");
		await check(page, `audit-change-${device}`);
		await window.getByRole("tab", { name: "Whole operation" }).click();
		await expect(window.getByText("Loading")).toHaveCount(0);
		await check(page, `audit-operation-${device}`);
		await window.getByRole("tab", { name: "Full history" }).click();
		await expect(window.getByRole("list", { name: "Changes" })).toBeVisible();
		await check(page, `audit-record-${device}`);
	});
}
