import { expect, test } from "vitest";
import { dayInPoland, dayKey, fromMomentField, toMomentField } from "#/components/data/dates";

test("a field and a moment are the same time where the person is", () => {
	const typed = "2026-12-30T09:05";
	const moment = fromMomentField(typed);
	expect(moment).toBe(new Date(2026, 11, 30, 9, 5).toISOString());
	expect(toMomentField(moment)).toBe(typed);
	expect(dayKey(moment ?? "")).toBe("2026-12-30");
});

test("a day in Poland begins before the one in UTC", () => {
	expect(dayInPoland(new Date("2026-12-30T22:59:59Z"))).toBe("2026-12-30");
	expect(dayInPoland(new Date("2026-12-30T23:00:00Z"))).toBe("2026-12-31");
	expect(dayInPoland(new Date("2026-06-30T22:00:00Z"))).toBe("2026-07-01");
});

test("an empty field is no moment", () => {
	expect(fromMomentField("")).toBeNull();
	expect(toMomentField(null)).toBe("");
});
