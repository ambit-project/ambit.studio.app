/** What the API takes: a square of this side, and not more bytes. */
const SIDE = 256;
const MAX_BYTES = 100 * 1024;

/**
 * Cuts the middle out of a picture and makes it small. Drawing it again also leaves out everything the camera has added,
 * e.g. where it was taken. Returns the address of a JPEG with the content in it, or nothing when it is not a picture.
 */
export async function cropPicture(file: File): Promise<string | undefined> {
	const picture = await createImageBitmap(file).catch(() => undefined);
	const canvas = document.createElement("canvas");
	canvas.width = SIDE;
	canvas.height = SIDE;
	const context = canvas.getContext("2d");
	if (!picture || !context) {
		return undefined;
	}
	const side = Math.min(picture.width, picture.height);
	const left = (picture.width - side) / 2;
	const top = (picture.height - side) / 2;
	// A JPEG has no transparency, and without this it would be black.
	context.fillStyle = "white";
	context.fillRect(0, 0, SIDE, SIDE);
	context.imageSmoothingQuality = "high";
	context.drawImage(picture, left, top, side, side, 0, 0, SIDE, SIDE);
	picture.close();
	return [0.9, 0.75, 0.5]
		.map((quality) => canvas.toDataURL("image/jpeg", quality))
		.find((address) => (contentOf(address).length * 3) / 4 <= MAX_BYTES);
}

/** The part of the address after the comma, in Base64. */
export const contentOf = (address: string) => address.slice(address.indexOf(",") + 1);
