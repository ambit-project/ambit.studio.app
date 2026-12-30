import { expect, test } from "vitest";
import { addDays } from "#/components/moments/days";
import { byDay, move, periodName, weeksOf } from "#/features/activities/calendar/days";

const at = (day: number, hour: number, minute = 0) =>
	new Date(2026, 11, day, hour, minute).toISOString();

test("a month has whole weeks from Monday", () => {
	const weeks = weeksOf(undefined, "2026-12-30");
	expect(weeks).toHaveLength(5);
	expect(weeks[0]?.[0]).toBe("2026-11-30");
	expect(weeks[4]?.[6]).toBe("2027-01-03");
	// February 2027 starts on Monday and has exactly four weeks.
	expect(weeksOf(undefined, "2027-02-14").flat()).toHaveLength(28);
	// August 2026 starts on Saturday and ends on Monday.
	expect(weeksOf(undefined, "2026-08-01")).toHaveLength(6);
});

test("a week starts on Monday, also seen from Sunday", () => {
	expect(weeksOf("week", "2027-01-03")).toEqual([
		[
			"2026-12-28",
			"2026-12-29",
			"2026-12-30",
			"2026-12-31",
			"2027-01-01",
			"2027-01-02",
			"2027-01-03",
		],
	]);
	expect(periodName("week", "2027-01-03", weeksOf("week", "2027-01-03"))).toBe(
		"28 Dec 2026 – 3 Jan 2027",
	);
});

test("the next month is never skipped, and no day is lost when the clocks change", () => {
	expect(move(undefined, "2027-01-31", 1)).toBe("2027-02-01");
	expect(move(undefined, "2027-01-31", -1)).toBe("2026-12-01");
	expect(move("week", "2026-12-30", 1)).toBe("2027-01-06");
	expect(addDays("2026-03-28", 2)).toBe("2026-03-30");
	expect(addDays("2026-10-24", 2)).toBe("2026-10-26");
});

test("something is on each day it lasts", () => {
	const call = { startsAt: at(30, 9), endsAt: null };
	const night = { startsAt: at(29, 22), endsAt: at(30, 6) };
	const evening = { startsAt: at(29, 20), endsAt: at(30, 0) };
	const empty = { startsAt: at(31, 0), endsAt: at(31, 0) };
	const days = byDay([evening, night, call, empty], ["2026-12-29", "2026-12-30", "2026-12-31"]);
	expect([...days.values()]).toEqual([[evening, night], [night, call], [empty]]);
});
