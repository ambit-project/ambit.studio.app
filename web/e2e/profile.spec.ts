import { expect, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { openAs, signIn } from "./people";
import { pictureFile } from "./pictureFile";

test("a person adds a picture, sees it before saving, and removes it", async ({ browser }) => {
	const page = await openAs(browser, "Delivery", "/");
	await page.getByRole("button", { name: "your account" }).click();
	await page.getByRole("menuitem", { name: "Your profile" }).click();
	await expect(page.getByRole("heading", { level: 1, name: /^Person e2e/ })).toBeVisible();
	await expect(page.getByRole("main")).toContainText("projects.manage");

	await page.getByRole("button", { name: "Add picture" }).click();
	const form = page.getByRole("dialog", { name: "Add picture" });
	await form.getByRole("button", { name: "Save picture" }).click();
	await expect(form.getByLabel("Picture")).toHaveAccessibleDescription(/Choose a file\./);
	await form
		.getByLabel("Picture")
		.setInputFiles({ name: "x.png", mimeType: "image/png", buffer: Buffer.from("not a picture") });
	await expect(form.getByLabel("Picture")).toHaveAccessibleDescription(/not a picture/);
	await form.getByLabel("Picture").setInputFiles(await pictureFile(page));
	await expect(form.getByText("This is how it will look.")).toBeVisible();
	await check(page, "profile-picture");
	await form.getByRole("button", { name: "Save picture" }).click();
	await expect(form).toHaveCount(0);

	// In the title and in the menu, and really loaded from the storage.
	const pictures = page.locator('img[src^="/api/avatars/"]');
	await expect(pictures).toHaveCount(2);
	await expect
		.poll(() => pictures.first().evaluate((image: HTMLImageElement) => image.naturalWidth))
		.toBe(256);
	await page.reload();
	await expect(pictures).toHaveCount(2);

	await page.getByRole("button", { name: "Remove picture" }).click();
	await expect(pictures).toHaveCount(0);
	await expect(page.getByRole("button", { name: "Add picture" })).toBeVisible();
});

test("a key of an agent is shown once, works, and stops when it is revoked", async ({
	browser,
	playwright,
	baseURL,
}) => {
	const page = await openAs(browser, /^Sales Companies/, "/profile");
	await page.getByRole("button", { name: "New key" }).click();
	const form = page.getByRole("dialog", { name: "New key" });
	await form.getByRole("button", { name: "Create key" }).click();
	await expect(form.getByLabel("Name")).toHaveAccessibleDescription(/1 to 100 characters/);
	await form.getByLabel("Name").fill("Laptop");
	await expect(form.getByLabel("The agent may")).toHaveValue("read");
	await form.getByRole("button", { name: "Create key" }).click();
	const shown = page.getByRole("dialog", { name: "New key" });
	const key = await shown.getByRole("code").filter({ hasText: "pat_" }).innerText();
	expect(key).toMatch(/^pat_[\w-]{43}$/);
	await check(page, "agent-key-shown");
	await shown.getByRole("button", { name: "Done" }).click();
	expect(await page.content()).not.toContain(key);

	// Without the cookie of the page, as an agent does.
	const agent = await playwright.request.newContext({ baseURL });
	const ask = () =>
		agent.post("/mcp", {
			headers: {
				Authorization: `Bearer ${key}`,
				Accept: "application/json, text/event-stream",
			},
			data: { jsonrpc: "2.0", id: 1, method: "tools/list" },
		});
	const answer = await ask();
	const text = await answer.text();
	expect(answer.status(), text).toBe(200);
	expect(text).toContain("crm_leads_list");
	expect(text).not.toContain("crm_note_create");

	await page.reload();
	const row = page.getByRole("list", { name: "Keys for agents" }).getByRole("listitem");
	await expect(row).toContainText("Only reads");
	await expect(row).toContainText("last used");
	for (const [device, size] of DEVICES) {
		await page.setViewportSize(size);
		await check(page, `${device}-agent-keys`);
	}
	await page.getByRole("button", { name: "Revoke Laptop" }).click();
	await page.getByRole("button", { name: "Revoke", exact: true }).click();
	await expect(row).toHaveCount(0);
	expect((await ask()).status()).toBe(401);
});

test("a person sees a wrong password and signs out in another place", async ({ browser }) => {
	const page = await openAs(browser, /^Sales Companies/, "/profile");
	const login = await page.getByText(/^e2e-/).first().innerText();
	const other = await (await browser.newContext()).newPage();
	await other.goto("/");
	await signIn(other, { login, password: "a wrong password" });
	await expect(other.getByRole("alert")).toBeVisible();
	await signIn(other, { login, password: "my own long password" });
	await expect(other.getByRole("heading", { name: /^Hello/ })).toBeVisible();

	await page.reload();
	const signIns = page.getByRole("list", { name: "Last sign-ins" });
	await expect(signIns.getByRole("listitem").nth(0)).toContainText("Signed in");
	await expect(signIns.getByRole("listitem").nth(1)).toContainText("Wrong password");
	await expect(signIns.getByRole("listitem").nth(1)).toContainText(/Chrome on .*\d+\.\d+/);

	const sessions = page.getByRole("list", { name: "Signed in now" });
	await expect(sessions.getByRole("listitem").first()).toContainText("This browser");
	await sessions.getByRole("button", { name: "Sign out" }).first().click();
	await expect(sessions.getByRole("listitem")).toHaveCount(1);
	await other.reload();
	await expect(other.getByRole("heading", { name: "Sign in" })).toBeVisible();
});

test("an administrator opens the profile of anybody, and others only their own", async ({
	browser,
}) => {
	const page = await openAs(browser, /^Sales Companies/, "/profile");
	const login = await page.getByText(/^e2e-/).first().innerText();
	const administrator = await (await browser.newContext()).newPage();
	await administrator.goto("/accounts");
	await signIn(administrator);
	await administrator.getByRole("link", { name: `Person ${login}` }).click();
	await expect(administrator.getByRole("heading", { name: `Person ${login}` })).toBeVisible();
	await expect(administrator.getByRole("button", { name: "Add picture" })).toHaveCount(0);

	await page.goto(new URL(administrator.url()).pathname);
	await expect(page.getByText("You have no access to this page")).toBeVisible();
});

for (const [device, viewport] of DEVICES) {
	test(`the profile is accessible on a ${device}`, async ({ browser }) => {
		const page = await openAs(browser, "Sales manager", "/profile");
		await page.setViewportSize(viewport);
		await expect(page.getByRole("list", { name: "Last sign-ins" })).toBeVisible();
		await check(page, `profile-${device}`);
	});
}
