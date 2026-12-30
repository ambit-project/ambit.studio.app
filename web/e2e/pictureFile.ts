import type { Page } from "@playwright/test";

/** A wide picture, red on the left and blue on the right, made by the browser. */
export async function pictureFile(page: Page) {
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
		name: "picture.png",
		mimeType: "image/png",
		buffer: Buffer.from(address.split(",")[1] ?? "", "base64"),
	};
}
