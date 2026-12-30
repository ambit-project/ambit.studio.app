import { dayInPoland } from "#/components/data/dates";
import { startInPoland } from "#/components/data/months";

export type Length = "day" | "week" | "month";

/** Days are texts like 2026-12-30, so no time zone can move them. */
const utc = (day: string) => new Date(`${day}T00:00:00Z`);
const text = (date: Date) => date.toISOString().slice(0, 10);

function plus(day: string, days: number) {
	const date = utc(day);
	date.setUTCDate(date.getUTCDate() + days);
	return text(date);
}

function firstOf(length: Length, day: string) {
	if (length === "month") {
		return `${day.slice(0, 7)}-01`;
	}
	// A week begins on Monday.
	return length === "week" ? plus(day, -((utc(day).getUTCDay() + 6) % 7)) : day;
}

function nextFirst(length: Length, first: string) {
	if (length === "month") {
		const date = utc(first);
		date.setUTCMonth(date.getUTCMonth() + 1);
		return text(date);
	}
	return plus(first, length === "week" ? 7 : 1);
}

const DAY = new Intl.DateTimeFormat("en-GB", {
	weekday: "long",
	day: "numeric",
	month: "long",
	timeZone: "UTC",
});
const DAY_AND_YEAR = new Intl.DateTimeFormat("en-GB", {
	weekday: "short",
	day: "numeric",
	month: "short",
	year: "numeric",
	timeZone: "UTC",
});
const RANGE = new Intl.DateTimeFormat("en-GB", {
	day: "numeric",
	month: "short",
	year: "numeric",
	timeZone: "UTC",
});
const MONTH = new Intl.DateTimeFormat("en-GB", { month: "long", year: "numeric", timeZone: "UTC" });

export const dayName = (day: string) => DAY.format(utc(day));

function nameOf(length: Length, first: string, last: string) {
	if (length === "month") {
		return MONTH.format(utc(first));
	}
	return length === "week"
		? RANGE.formatRange(utc(first), utc(last))
		: DAY_AND_YEAR.format(utc(first));
}

/** The day, the week or the month in which this day is. */
export function periodOf(length: Length, day: string, now = new Date()) {
	const today = dayInPoland(now);
	const first = firstOf(length, day);
	const next = nextFirst(length, first);
	const last = plus(next, -1);
	return {
		first,
		last,
		name: nameOf(length, first, last),
		/** Any day of the one before, and of the one after. */
		before: plus(first, -1),
		after: next,
		/** It still lasts, or has not begun, so its numbers will grow. */
		isFinished: last < today,
		/** For a list of moments: from the first one, to the first one that is outside. */
		from: startInPoland(first),
		to: startInPoland(next),
	};
}

export type Period = ReturnType<typeof periodOf>;
