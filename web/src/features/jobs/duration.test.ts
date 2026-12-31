import { expect, test } from "vitest";
import { duration } from "#/features/jobs/duration";

test.each([
	[0, "0 ms"],
	[999, "999 ms"],
	[1000, "1.0 s"],
	[1250, "1.3 s"],
	[59_949, "59.9 s"],
	[59_960, "1 min 0 s"],
	[125_000, "2 min 5 s"],
])("%i ms is %s", (milliseconds, text) => {
	expect(duration(milliseconds)).toBe(text);
});
