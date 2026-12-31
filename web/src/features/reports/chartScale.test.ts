import { expect, test } from "vitest";
import { topOf } from "#/features/reports/chartScale";

test("the axis ends with a round number not below the highest value", () => {
	expect([1, 13, 200, 201, 4_100, 96_000].map(topOf)).toEqual([1, 15, 200, 300, 5_000, 100_000]);
});

test("a year without sales has an axis too", () => {
	expect(topOf(0)).toBe(1);
});
