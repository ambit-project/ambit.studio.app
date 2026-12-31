import { expect, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { signIn } from "./people";

test("a key is shown once, works, and stops when it is revoked", async ({
	page,
	context,
	playwright,
	baseURL,
}) => {
	await context.grantPermissions(["clipboard-read", "clipboard-write"]);
	await page.goto("/api-keys");
	await signIn(page);
	const name = `E2E ${crypto.randomUUID().slice(0, 8)}`;
	await page.getByRole("button", { name: "New key" }).click();
	const form = page.getByRole("dialog", { name: "New key" });
	await form.getByRole("button", { name: "Create key" }).click();
	await expect(form.getByLabel("Name")).toHaveAccessibleDescription(/1 to 100 characters/);
	await form.getByLabel("Name").fill(name);
	await expect(form.getByLabel("Valid for")).toHaveValue("90");
	await form.getByLabel("Valid for").selectOption("30");
	await form.getByRole("button", { name: "Create key" }).click();

	const shown = page.getByRole("dialog", { name: "New key" });
	const key = await shown.getByRole("code").innerText();
	expect(key).toMatch(/^sk_[\w-]{43}$/);
	await shown.getByRole("button", { name: "Copy" }).click();
	await expect(shown.getByRole("status")).toHaveText("Copied");
	expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(key);
	for (const [device, size] of DEVICES) {
		await page.setViewportSize(size);
		await check(page, `${device}-api-key-shown`);
	}
	await page.setViewportSize({ width: 1280, height: 800 });
	await shown.getByRole("button", { name: "Done" }).click();

	const row = page.getByRole("row", { name });
	await expect(row).toContainText("Active");
	await expect(row).toContainText(key.slice(0, 7));
	await expect(row).toContainText("Never");
	expect(await page.content()).not.toContain(key);
	expect(page.url()).not.toContain("sk_");
	expect(
		await page.evaluate(() => JSON.stringify([{ ...localStorage }, { ...sessionStorage }])),
	).not.toContain("sk_");

	// Without the cookie of the page, as a pipeline does.
	const pipeline = await playwright.request.newContext({ baseURL });
	const reload = () => pipeline.post("/api/admin/contract-reload", { headers: { "X-Admin": key } });
	const answer = await reload();
	expect(answer.status(), await answer.text()).toBe(200);
	expect((await answer.json()).map(({ name }: { name: string }) => name)).toEqual([
		"gateway",
		"crm",
		"delivery",
		"billing",
		"jobs",
		"mcp",
	]);
	await page.reload();
	await expect(row).not.toContainText("Never");

	for (const [device, size] of DEVICES) {
		await page.setViewportSize(size);
		await check(page, `${device}-api-keys`);
	}
	await page.setViewportSize({ width: 1280, height: 800 });
	await page.getByRole("button", { name: `Revoke ${name}` }).click();
	await page.getByRole("button", { name: "Revoke", exact: true }).click();
	await expect(row).toContainText("Revoked");
	expect((await reload()).status()).toBe(401);
});
