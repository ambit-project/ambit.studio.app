import { cn } from "cn";
import { type KeyboardEvent, useState } from "react";
import { dayKey } from "#/components/data/dates";
import { addDays } from "#/components/moments/days";
import type { Activity } from "#/features/activities/activityQueries";
import { CalendarEntry } from "#/features/activities/calendar/CalendarEntry";
import { weekday, wholeDay } from "#/features/activities/calendar/days";

/** More of them would make one week of a month much higher than the others. */
const MOST = 3;

const ARROWS: Record<string, number> = { ArrowLeft: -1, ArrowRight: 1, ArrowUp: -7, ArrowDown: 7 };

type Props = {
	label: string;
	weeks: string[][];
	/** Days outside of it are dimmed. Nothing for a week. */
	month: string | undefined;
	activities: Map<string, Activity[]>;
	onOpen: (activity: Activity) => void;
	/** Nothing for somebody who may only look. */
	onPlan: ((day: string) => void) | undefined;
	onShowWeek: (day: string) => void;
};

/** A month or a week on a wide screen. Arrows move between days, and Enter plans something on one. */
export function CalendarGrid({
	label,
	weeks,
	month,
	activities,
	onOpen,
	onPlan,
	onShowWeek,
}: Props) {
	const today = dayKey(new Date());
	const days = weeks.flat();
	const [chosen, setChosen] = useState(today);
	// Only one day is a stop of the Tab key.
	const stop = [chosen, today].find((day) => days.includes(day)) ?? days[0];

	const walk = (event: KeyboardEvent<HTMLElement>, day: string) => {
		const next = addDays(day, ARROWS[event.key] ?? 0);
		const there = event.currentTarget
			.closest("table")
			?.querySelector<HTMLElement>(`[data-day="${next}"]`);
		if (event.key in ARROWS && there) {
			event.preventDefault();
			setChosen(next);
			there.focus();
		}
	};

	return (
		<table aria-label={label} className="w-full table-fixed max-md:hidden">
			<thead>
				<tr className="bg-table-head text-table-head-foreground">
					{weeks[0]?.map((day) => (
						<th key={day} scope="col" className="h-7.5 px-2 text-left font-semibold">
							{weekday(day)}
						</th>
					))}
				</tr>
			</thead>
			<tbody>
				{weeks.map((week) => (
					<tr key={week[0]} className="border-b last:border-b-0">
						{week.map((day) => {
							const items = activities.get(day) ?? [];
							const shown = month && items.length > MOST ? items.slice(0, MOST - 1) : items;
							const number = Number(day.slice(8));
							const look = cn(
								"grid h-6 min-w-6 place-items-center rounded-full px-1 font-mono text-xs",
								day === today && "bg-primary font-bold text-primary-foreground",
							);
							return (
								<td
									key={day}
									className={cn(
										"border-r p-1 align-top last:border-r-0",
										month ? "h-28" : "h-96",
										month && !day.startsWith(month) && "bg-muted text-muted-foreground",
									)}
								>
									{onPlan ? (
										<button
											type="button"
											data-day={day}
											tabIndex={day === stop ? 0 : -1}
											aria-label={`${wholeDay(day)}, plan something`}
											aria-current={day === today ? "date" : undefined}
											title="Plan something"
											onClick={() => {
												setChosen(day);
												onPlan(day);
											}}
											onKeyDown={(event) => walk(event, day)}
											className={cn(
												look,
												day !== today && "hover:bg-secondary hover:text-foreground",
											)}
										>
											{number}
										</button>
									) : (
										<span className={cn(look, "w-fit")}>{number}</span>
									)}
									{items.length > 0 && (
										<ul aria-label={wholeDay(day)} className="mt-1 grid gap-1">
											{shown.map((activity) => (
												<li key={activity.id} className="min-w-0">
													<CalendarEntry activity={activity} full={!month} onOpen={onOpen} />
												</li>
											))}
											{shown.length < items.length && (
												<li>
													<button
														type="button"
														onClick={() => onShowWeek(day)}
														className="px-1.5 text-xs font-semibold text-primary underline-offset-4 hover:underline"
													>
														{items.length - shown.length} more
														<span className="sr-only"> on {wholeDay(day)}, show the week</span>
													</button>
												</li>
											)}
										</ul>
									)}
								</td>
							);
						})}
					</tr>
				))}
			</tbody>
		</table>
	);
}
