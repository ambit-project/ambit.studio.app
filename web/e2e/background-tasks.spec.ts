import { expect, type Page, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { addLead } from "./newLead";
import { addOffer, addOfferLine } from "./newOffer";
import { openAs, signIn } from "./people";

const SALES = /^Sales Companies/;

const doneOf = async (page: Page, kind: string) => {
	const row = page.getByRole("table", { name: "Kinds of tasks" }).getByRole("row", { name: kind });
	return Number(await row.getByRole("cell").nth(1).innerText());
};

test("a drawn offer is counted, and who may not see it learns why", async ({ page, browser }) => {
	test.setTimeout(60_000);
	await page.goto("/background-tasks");
	await signIn(page);
	await expect(page.getByRole("table", { name: "Kinds of tasks" })).toBeVisible();
	const before = await doneOf(page, "Draw an offer as PDF");

	const sales = await openAs(browser, SALES, "/companies");
	await addLead(sales);
	await addOffer(sales);
	await addOfferLine(sales, "Pages", "1000");
	await sales.getByRole("button", { name: "Approve" }).click();
	await expect(sales.getByRole("link", { name: "Download PDF" })).toBeVisible({ timeout: 20_000 });

	// Without loading the page again.
	await expect
		.poll(() => doneOf(page, "Draw an offer as PDF"), { timeout: 15_000 })
		.toBeGreaterThan(before);

	await sales.goto("/background-tasks");
	await expect(sales.getByText("You have no access to this page")).toBeVisible();
	await expect(sales.getByRole("main")).toContainText("jobs.view");
});

/** The answer is made here, because nothing fails in a healthy system. The rules of a retry have tests in .NET. */
test("a failed task can be tried again after a question", async ({ page }) => {
	const task = {
		id: "0197f3a0-0000-7000-8000-000000000001",
		kind: "offer_mail",
		kindName: "Send an offer by mail",
		actorId: null,
		actorName: "Anna",
		attempts: 5,
		createdAt: "2026-12-30T09:00:00Z",
		failedAt: "2026-12-30T09:45:00Z",
		errorCode: "mail_postponed",
		error: "The mail server did not take the mail.",
	};
	let items = [task];
	await page.route("**/api/jobs/failed-tasks?*", (route) =>
		route.fulfill({ json: { items, hasMore: false, next: null } }),
	);
	const asked: unknown[] = [];
	await page.route("**/api/jobs/task-retry", (route) => {
		asked.push(route.request().postDataJSON());
		items = [];
		return route.fulfill({ status: 204 });
	});

	await page.goto("/background-tasks");
	await signIn(page);
	for (const [device, size] of DEVICES) {
		await page.setViewportSize(size);
		await expect(page.getByRole("button", { name: /^Retry/ })).toBeVisible();
		await check(page, `${device}-failed-tasks`);
	}
	await page.getByRole("button", { name: /^Retry/ }).click();
	const question = page.getByRole("alertdialog");
	await question.getByRole("button", { name: "Leave it" }).click();
	await expect(question).toHaveCount(0);
	expect(asked).toEqual([]);

	await page.getByRole("button", { name: /^Retry/ }).click();
	await question.getByRole("button", { name: "Retry" }).click();
	await expect(page.getByText("No task has failed.")).toBeVisible();
	expect(asked).toEqual([{ id: task.id }]);
});
