import { expect, test } from "vitest";
import { monthAndYear, monthRange } from "#/components/data/months";

test("a month starts and ends at midnight in Poland", () => {
	expect(monthRange("2026-12")).toEqual({
		from: "2026-11-30T23:00:00.000Z",
		to: "2026-12-31T23:00:00.000Z",
	});
	// The clocks change in it.
	expect(monthRange("2026-03")).toEqual({
		from: "2026-02-28T23:00:00.000Z",
		to: "2026-03-31T22:00:00.000Z",
	});
	expect(monthAndYear("2026-03")).toBe("March 2026");
});
