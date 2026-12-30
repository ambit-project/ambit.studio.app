import { expect, test } from "vitest";
import { periodOf } from "#/features/actions/report/periods";

const NOW = new Date("2026-12-30T12:00:00Z");

test("a week begins on Monday, also over the end of a year", () => {
	const week = periodOf("week", "2027-01-03", NOW);
	expect(week).toMatchObject({ first: "2026-12-28", last: "2027-01-03", isFinished: false });
	expect(week.name).toMatch(/^28 Dec 2026\s*–\s*3 Jan 2027$/);
	expect(week).toMatchObject({ before: "2026-12-27", after: "2027-01-04" });
	expect(periodOf("week", "2026-12-14", NOW)).toMatchObject({
		first: "2026-12-14",
		last: "2026-12-20",
		isFinished: true,
	});
});

test("a month has as many days as it should", () => {
	expect(periodOf("month", "2028-02-10", NOW)).toMatchObject({
		first: "2028-02-01",
		last: "2028-02-29",
		name: "February 2028",
	});
	expect(periodOf("month", "2026-12-31", NOW).after).toBe("2027-01-01");
});

test("a day lasts from midnight to midnight in Poland, also when the clocks change", () => {
	expect(periodOf("day", "2026-03-29", NOW)).toMatchObject({
		from: "2026-03-28T23:00:00.000Z",
		to: "2026-03-29T22:00:00.000Z",
	});
	expect(periodOf("day", "2026-10-25", NOW)).toMatchObject({
		from: "2026-10-24T22:00:00.000Z",
		to: "2026-10-25T23:00:00.000Z",
	});
});

test("a period is finished when its last day is over in Poland", () => {
	expect(periodOf("day", "2026-12-30", new Date("2026-12-30T22:59:00Z")).isFinished).toBe(false);
	expect(periodOf("day", "2026-12-30", new Date("2026-12-30T23:00:00Z")).isFinished).toBe(true);
});
