import { expect, test } from "vitest";
import { logoSize } from "#/features/companies/logo/logoSize";

test.each([
	[600, 200, 600, 200],
	[1600, 400, 800, 200],
	[1000, 1000, 400, 400],
	[5000, 2, 800, 1],
])("%i × %i becomes %i × %i", (width, height, newWidth, newHeight) => {
	expect(logoSize(width, height)).toEqual({ width: newWidth, height: newHeight });
});
