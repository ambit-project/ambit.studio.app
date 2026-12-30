import { expect, test } from "vitest";
import { dayKey, fromMomentField, toMomentField } from "#/components/data/dates";

test("a field and a moment are the same time where the person is", () => {
	const typed = "2026-12-30T09:05";
	const moment = fromMomentField(typed);
	expect(moment).toBe(new Date(2026, 11, 30, 9, 5).toISOString());
	expect(toMomentField(moment)).toBe(typed);
	expect(dayKey(moment ?? "")).toBe("2026-12-30");
});

test("an empty field is no moment", () => {
	expect(fromMomentField("")).toBeNull();
	expect(toMomentField(null)).toBe("");
});
