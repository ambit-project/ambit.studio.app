import { dayKey } from "#/components/data/dates";
import { addDays, addMonths, weekStart, weeksOfMonth } from "#/components/moments/days";

const toDate = (day: string) => new Date(`${day}T00:00:00Z`);

export type View = "week" | undefined;

/** Whole weeks from Monday. A month also has the days around it that fill its weeks. */
export function weeksOf(view: View, day: string): string[][] {
	if (!view) {
		return weeksOfMonth(day);
	}
	const monday = weekStart(day);
	return [Array.from({ length: 7 }, (_, index) => addDays(monday, index))];
}

/** A day in the next week or month, or in an earlier one. */
export const move = (view: View, day: string, step: 1 | -1) =>
	view ? addDays(day, 7 * step) : addMonths(`${day.slice(0, 7)}-01`, step);

type Lasting = { startsAt: string; endsAt: string | null };

/** What happens on each day. Something that lasts past midnight is on each of its days. */
export function byDay<Item extends Lasting>(items: Item[], days: string[]) {
	const found = new Map<string, Item[]>(days.map((day) => [day, []]));
	for (const item of items) {
		const first = dayKey(item.startsAt);
		// What ends at midnight does not reach the next day.
		const end = item.endsAt && new Date(new Date(item.endsAt).getTime() - 1);
		const last = end ? dayKey(end) : first;
		for (const [day, there] of found) {
			if (day === first || (day > first && day <= last)) {
				there.push(item);
			}
		}
	}
	return found;
}

const format = (options: Intl.DateTimeFormatOptions) => {
	const formatter = new Intl.DateTimeFormat("en-GB", { ...options, timeZone: "UTC" });
	return (day: string) => formatter.format(toDate(day));
};

export const weekday = format({ weekday: "short" });
export const wholeDay = format({ weekday: "long", day: "numeric", month: "long" });
const monthAndYear = format({ month: "long", year: "numeric" });
const shortDay = format({ day: "numeric", month: "short", year: "numeric" });

export const periodName = (view: View, day: string, weeks: string[][]) =>
	view === "week"
		? `${shortDay(weeks[0]?.[0] ?? day)} – ${shortDay(weeks[0]?.[6] ?? day)}`
		: monthAndYear(day);
