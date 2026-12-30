/** What the API takes. */
export const MAX_WIDTH = 800;
export const MAX_HEIGHT = 400;

/** Smaller when it has to be, and never bigger. */
export function logoSize(width: number, height: number) {
	const scale = Math.min(1, MAX_WIDTH / width, MAX_HEIGHT / height);
	return {
		width: Math.max(1, Math.round(width * scale)),
		height: Math.max(1, Math.round(height * scale)),
	};
}
