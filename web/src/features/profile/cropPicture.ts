import { newCanvas, openPicture, toSmallJpeg } from "#/components/forms/pictures";

/** What the API takes: a square of this side, and not more bytes. */
const SIDE = 256;
const MAX_BYTES = 100 * 1024;

/**
 * Cuts the middle out of a picture and makes it small. Drawing it again also leaves out everything the camera has added,
 * e.g. where it was taken. Returns the address of a JPEG with the content in it, or nothing when it is not a picture.
 */
export async function cropPicture(file: File): Promise<string | undefined> {
	const picture = await openPicture(file);
	if (!picture) {
		return undefined;
	}
	const { canvas, context } = newCanvas(SIDE, SIDE);
	const side = Math.min(picture.width, picture.height);
	const left = (picture.width - side) / 2;
	const top = (picture.height - side) / 2;
	// A JPEG has no transparency, and without this it would be black.
	context.fillStyle = "white";
	context.fillRect(0, 0, SIDE, SIDE);
	context.drawImage(picture, left, top, side, side, 0, 0, SIDE, SIDE);
	picture.close();
	return toSmallJpeg(canvas, MAX_BYTES);
}
