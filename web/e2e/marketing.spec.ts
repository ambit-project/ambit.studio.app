import { readFileSync } from "node:fs";
import { expect, type Page, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { DELIVERY, unique } from "./clients";
import { openAs } from "./people";
import { pictureFile } from "./pictureFile";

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

const PDF = {
	name: "Zażółć.pdf",
	mimeType: "application/pdf",
	buffer: Buffer.from("%PDF-1.7 text"),
};

test("files and links from the work", async ({ browser }) => {
	test.setTimeout(90_000);
	const [seller, maker] = await Promise.all([
		openAs(browser, SALES, "/marketing"),
		openAs(browser, MARKETING, "/marketing"),
	]);
	await order(seller, unique());
	// Nothing to see and nothing to do.
	await expect(seller.getByRole("list", { name: "History of statuses" })).toBeVisible();
	await expect(seller.getByRole("region", { name: "Files" })).toHaveCount(0);
	await expect(seller.getByRole("region", { name: "Links" })).toHaveCount(0);

	await maker.goto(seller.url());
	await maker.getByRole("button", { name: "Take" }).click();
	const files = maker.getByRole("region", { name: "Files", exact: true });
	const chosen = maker.waitForEvent("filechooser");
	await files.getByRole("button", { name: "Add files" }).click();
	const picture = await pictureFile(maker);
	await (await chosen).setFiles([
		picture,
		PDF,
		{ name: "photo.png", mimeType: "image/png", buffer: Buffer.from("<script>") },
		{ name: "empty.pdf", mimeType: "application/pdf", buffer: Buffer.alloc(0) },
		{ name: "big.pdf", mimeType: "application/pdf", buffer: Buffer.alloc(10 * 1024 * 1024 + 1) },
	]);
	const saved = files.getByRole("list", { name: "Files", exact: true }).getByRole("listitem");
	const sending = files.getByRole("list", { name: "Files being sent" }).getByRole("listitem");
	await expect(saved).toHaveCount(2);
	await expect(sending).toHaveCount(3);
	await expect(sending.filter({ hasText: "photo.png" })).toContainText("not a PNG");
	await expect(sending.filter({ hasText: "empty.pdf" })).toContainText("empty");
	await expect(sending.filter({ hasText: "big.pdf" })).toContainText("10 MB");
	for (const name of ["photo.png", "empty.pdf", "big.pdf"]) {
		await files.getByRole("button", { name: `Dismiss ${name}` }).click();
	}
	await expect(sending).toHaveCount(0);

	// The same with a mouse.
	const dropped = await maker.evaluateHandle(() => {
		const data = new DataTransfer();
		data.items.add(new File(["%PDF-1.7 dropped"], "dropped.pdf", { type: "application/pdf" }));
		return data;
	});
	await files
		.getByRole("region", { name: "Drop files" })
		.dispatchEvent("drop", { dataTransfer: dropped });
	await expect(saved).toHaveCount(3);
	await files.getByRole("button", { name: "Delete dropped.pdf" }).click();
	await maker.getByRole("alertdialog").getByRole("button", { name: "Delete file" }).click();
	await expect(saved).toHaveCount(2);

	const links = maker.getByRole("region", { name: "Links" });
	await links.getByRole("button", { name: "Add link" }).click();
	const form = maker.getByRole("dialog", { name: "Add link" });
	await form.getByLabel("Address").fill("javascript:alert(1)");
	await form.getByLabel("What it is").fill("Post on LinkedIn");
	await form.getByRole("button", { name: "Add link" }).click();
	await expect(form.getByLabel("Address")).toHaveAttribute("aria-invalid", "true");
	await form.getByLabel("Address").fill("https://example.com/post");
	await form.getByRole("button", { name: "Add link" }).click();
	const link = links.getByRole("link", { name: "Post on LinkedIn" });
	await expect(link).toHaveAttribute("rel", "noreferrer");
	await expect(links).toContainText("example.com");
	for (const [device, viewport] of DEVICES) {
		await maker.setViewportSize(viewport);
		await check(maker, `request-results-${device}`);
	}
	await maker.setViewportSize(DEVICES[0][1]);
	await send(maker, "The text");
	await expect(files.getByRole("button", { name: "Add files" })).toHaveCount(0);

	await seller.reload();
	const seen = seller.getByRole("region", { name: "Files", exact: true });
	await expect(seen.getByRole("button", { name: /Delete/ })).toHaveCount(0);
	const download = seller.waitForEvent("download");
	await seen.getByRole("link", { name: PDF.name }).click();
	const file = await download;
	expect(file.suggestedFilename()).toBe(PDF.name);
	expect(readFileSync(await file.path())).toEqual(PDF.buffer);
	await seen.getByRole("button", { name: "Preview picture.png" }).click();
	const shown = seller.getByRole("dialog").getByRole("img", { name: "picture.png" });
	await expect(shown).toHaveJSProperty("naturalWidth", 600);
	await seller.getByRole("button", { name: "Close" }).click();
	await seller.getByRole("button", { name: "Accept" }).click();
	await seller.getByRole("alertdialog").getByRole("button", { name: "Accept" }).click();
	await expect(seller.getByRole("button", { name: "Accept" })).toHaveCount(0);

	// The post is published after it was accepted.
	await maker.reload();
	await expect(links.getByRole("button", { name: "Delete Post on LinkedIn" })).toHaveCount(0);
	await links.getByRole("button", { name: "Add link" }).click();
	await form.getByLabel("Address").fill("https://example.com/later");
	await form.getByLabel("What it is").fill("Published post");
	await form.getByRole("button", { name: "Add link" }).click();
	await expect(links.getByRole("button", { name: "Delete Published post" })).toBeVisible();

	await seller.getByRole("button", { name: "History" }).click();
	const changes = seller.getByRole("dialog").getByRole("list", { name: "Changes" });
	await expect(changes).toContainText("dropped.pdf");
	await expect(changes).toContainText("removed it");
	await expect(changes).toContainText("https://example.com/post");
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
