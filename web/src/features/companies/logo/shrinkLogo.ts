import { bytesOf, newCanvas, openPicture, toSmallJpeg } from "#/components/forms/pictures";
import { logoSize } from "#/features/companies/logo/logoSize";

const MAX_BYTES = 200 * 1024;

/**
 * Makes a logo as small as the API wants it, with its transparency. Only when it is a photograph, so too big as a PNG, it
 * becomes a JPEG on white. Returns the address with the content in it, or nothing when it is not a picture.
 */
export async function shrinkLogo(file: File): Promise<string | undefined> {
	const picture = await openPicture(file);
	if (!picture) {
		return undefined;
	}
	const { width, height } = logoSize(picture.width, picture.height);
	const { canvas, context } = newCanvas(width, height);
	context.drawImage(picture, 0, 0, width, height);
	picture.close();
	const png = canvas.toDataURL("image/png");
	if (bytesOf(png) <= MAX_BYTES) {
		return png;
	}
	context.globalCompositeOperation = "destination-over";
	context.fillStyle = "white";
	context.fillRect(0, 0, width, height);
	return toSmallJpeg(canvas, MAX_BYTES);
}
