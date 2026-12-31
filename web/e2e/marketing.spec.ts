import { expect, type Page, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { DELIVERY, unique } from "./clients";
import { openAs } from "./people";

const SALES = /^Sales Companies/;
const MARKETING = /^Marketing/;

/** Leaves the person on the page of the new request. */
async function order(page: Page, title: string) {
	await page.getByRole("button", { name: "New request" }).click();
	const form = page.getByRole("dialog", { name: "New request" });
	await form.getByLabel("Title").fill(title);
	await form.getByLabel("Due", { exact: true }).fill("30.6.2099");
	await form
		.getByLabel("What is needed")
		.fill("Acme has a new shop.\nSee https://example.com/acme.");
	await form.getByRole("button", { name: "Add request" }).click();
	// A post has to say where it goes.
	await expect(form.getByLabel("Channel")).toBeFocused();
	await form.getByLabel("Channel").selectOption("LinkedIn");
	await form.getByRole("button", { name: "Add request" }).click();
	await expect(page.getByRole("heading", { name: title, level: 1 })).toBeVisible();
}

const send = async (page: Page, text: string) => {
	await page.getByRole("button", { name: "Send for review" }).click();
	const form = page.getByRole("dialog", { name: "Send for review" });
	await form.getByLabel("Result").fill(text);
	await form.getByRole("button", { name: "Send" }).click();
	await expect(form).toHaveCount(0);
};

test("sales orders a post, returns it once, and accepts it", async ({ browser }) => {
	test.setTimeout(60_000);
	const [seller, maker] = await Promise.all([
		openAs(browser, SALES, "/marketing"),
		openAs(browser, MARKETING, "/marketing"),
	]);
	const title = unique();
	await order(seller, title);
	const address = seller.url();
	await expect(seller.getByRole("link", { name: "https://example.com/acme" })).toHaveAttribute(
		"href",
		"https://example.com/acme",
	);
	await expect(seller.getByRole("button", { name: "Take" })).toHaveCount(0);

	await expect(maker.getByRole("button", { name: "New request" })).toHaveCount(0);
	await maker.getByRole("searchbox").fill(title);
	await maker.getByRole("link", { name: title }).click();
	for (const name of ["Change", "Cancel request", "Accept"]) {
		await expect(maker.getByRole("button", { name })).toHaveCount(0);
	}
	await maker.getByRole("button", { name: "Take" }).click();
	await maker.getByRole("button", { name: "Send for review" }).click();
	const empty = maker.getByRole("dialog", { name: "Send for review" });
	await expect(empty.getByLabel("Result")).toBeFocused();
	await empty.getByRole("button", { name: "Send" }).click();
	await expect(empty.getByLabel("Result")).toHaveAttribute("aria-invalid", "true");
	await empty.getByRole("button", { name: "Cancel" }).click();
	await send(maker, "The first text");
	await expect(maker.getByRole("button", { name: "Send for review" })).toHaveCount(0);

	await seller.goto(address);
	await seller.getByRole("button", { name: "Return" }).click();
	const back = seller.getByRole("dialog", { name: "Return for changes" });
	await back.getByLabel("What to improve").fill("Shorter, please.");
	await back.getByRole("button", { name: "Return" }).click();
	const steps = seller.getByRole("list", { name: "History of statuses" }).getByRole("listitem");
	await expect(steps.first()).toContainText("Shorter, please.");

	await maker.goto("/marketing?mine=taken");
	await maker.getByRole("link", { name: title }).click();
	await expect(maker.getByText("Shorter, please.")).toBeVisible();
	await send(maker, "The second text");

	await seller.goto(address);
	await expect(seller.getByRole("region", { name: "Result" })).toContainText("The second text");
	await seller.getByRole("button", { name: "Accept" }).click();
	await seller.getByRole("alertdialog").getByRole("button", { name: "Accept" }).click();
	await expect(steps).toHaveCount(6);
	await expect(steps.first()).toContainText("Done");
	await expect(seller.getByRole("button", { name: "Cancel request" })).toHaveCount(0);

	await seller.getByRole("button", { name: "History" }).click();
	const changes = seller.getByRole("dialog").getByRole("list", { name: "Changes" });
	await expect(changes).toContainText("The first text");
	await expect(changes).toContainText("Assigned to");
	await expect(changes).not.toContainText("Unknown");
});

test("what was typed stays when somebody else was first", async ({ browser }) => {
	test.setTimeout(60_000);
	const page = await openAs(browser, SALES, "/marketing");
	const title = unique();
	await order(page, title);
	const other = await page.context().newPage();
	await other.goto(page.url());
	await page.getByRole("button", { name: "Change" }).click();
	const form = page.getByRole("dialog", { name: "Change request" });
	await form.getByLabel("What is needed").fill("My long text");

	// In another tab it is cancelled, so the button that opened the window goes away.
	await other.getByRole("button", { name: "Cancel request" }).click();
	await other.getByRole("alertdialog").getByRole("button", { name: "Cancel request" }).click();
	await expect(other.getByRole("button", { name: "Change" })).toHaveCount(0);
	await form.getByRole("button", { name: "Save" }).click();

	await expect(form.getByText("Someone changed this in the meantime.")).toBeVisible();
	await expect(form.getByLabel("What is needed")).toHaveValue("My long text");
});

test("another person from marketing takes the work over", async ({ browser }) => {
	test.setTimeout(60_000);
	const [seller, first, second] = await Promise.all([
		openAs(browser, SALES, "/marketing"),
		openAs(browser, MARKETING, "/marketing"),
		openAs(browser, MARKETING, "/marketing"),
	]);
	await order(seller, unique());
	await first.goto(seller.url());
	await first.getByRole("button", { name: "Take" }).click();
	await expect(first.getByRole("button", { name: "Send for review" })).toBeVisible();

	await second.goto(seller.url());
	await second.getByRole("button", { name: "Take over" }).click();
	await second.getByRole("alertdialog").getByRole("button", { name: "Take over" }).click();
	await expect(second.getByRole("button", { name: "Send for review" })).toBeVisible();

	await first.reload();
	await expect(first.getByRole("button", { name: "Take over" })).toBeVisible();
	await expect(first.getByRole("button", { name: "Send for review" })).toHaveCount(0);
});

test("delivery has no access to requests", async ({ browser }) => {
	const page = await openAs(browser, DELIVERY, "/marketing");
	await expect(page.getByRole("main")).toContainText("marketing.view");
});

for (const [device, viewport] of DEVICES) {
	test(`requests are accessible on a ${device}`, async ({ browser }) => {
		test.setTimeout(60_000);
		const page = await openAs(browser, SALES, "/marketing");
		await page.setViewportSize(viewport);
		await order(page, unique());
		await expect(page.getByRole("list", { name: "History of statuses" })).toBeVisible();
		await check(page, `request-${device}`);
		await page.getByRole("button", { name: "Change" }).click();
		await expect(page.getByRole("dialog").getByLabel("Channel")).toBeVisible();
		await check(page, `request-change-${device}`);
		await page.goto("/marketing?mine=ordered");
		const list = page.getByRole(device === "phone" ? "list" : "table", { name: "Requests" });
		await expect(list.getByRole("link")).toHaveCount(1);
		await check(page, `requests-${device}`);
	});
}
