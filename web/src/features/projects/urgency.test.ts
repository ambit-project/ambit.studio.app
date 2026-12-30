import { expect, test } from "vitest";
import { urgencyOf } from "#/features/projects/urgency";

test.each([
	["2026-12-29", "late"],
	["2026-12-30", "danger"],
	["2027-01-13", "danger"],
	["2027-01-14", "warning"],
	["2027-02-28", "warning"],
	["2027-03-01", "neutral"],
])("on 30 December 2026 the day %s is %s", (day, urgency) => {
	expect(urgencyOf(day, "2026-12-30")).toBe(urgency);
});
