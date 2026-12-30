import { expect, test } from "@playwright/test";
import { check, DEVICES } from "./check";
import { openAs, signIn } from "./people";

/** A wide picture, red on the left and blue on the right, made by the browser. */
async function pictureFile(page: import("@playwright/test").Page) {
	const address = await page.evaluate(() => {
		const canvas = document.createElement("canvas");
		canvas.width = 600;
		canvas.height = 300;
		const context = canvas.getContext("2d") as CanvasRenderingContext2D;
		context.fillStyle = "red";
		context.fillRect(0, 0, 300, 300);
		context.fillStyle = "blue";
		context.fillRect(300, 0, 300, 300);
		return canvas.toDataURL("image/png");
	});
	return {
		name: "me.png",
		mimeType: "image/png",
		buffer: Buffer.from(address.split(",")[1] ?? "", "base64"),
	};
}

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
