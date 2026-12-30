/** Reads a picture that somebody chose. Nothing when it is not one that the browser can open. */
export const openPicture = (file: File) => createImageBitmap(file).catch(() => undefined);

/** A canvas, and what draws on it. */
export function newCanvas(width: number, height: number) {
	const canvas = document.createElement("canvas");
	canvas.width = width;
	canvas.height = height;
	const context = canvas.getContext("2d") as CanvasRenderingContext2D;
	context.imageSmoothingQuality = "high";
	return { canvas, context };
}

/** The best JPEG that is not too big, as an address with the content in it. */
export const toSmallJpeg = (canvas: HTMLCanvasElement, maxBytes: number) =>
	[0.9, 0.75, 0.5]
		.map((quality) => canvas.toDataURL("image/jpeg", quality))
		.find((address) => bytesOf(address) <= maxBytes);

/** The part of the address after the comma, in Base64. */
export const contentOf = (address: string) => address.slice(address.indexOf(",") + 1);

export const bytesOf = (address: string) => (contentOf(address).length * 3) / 4;
