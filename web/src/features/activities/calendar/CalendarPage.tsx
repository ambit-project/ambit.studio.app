import { useQuery } from "@tanstack/react-query";
import { CalendarDays, CalendarRange, ChevronLeft, ChevronRight, Plus } from "lucide-react";
import { salesPeopleQuery } from "#/api/peopleQueries";
import { DataState } from "#/components/data/DataState";
import { dayKey } from "#/components/data/dates";
import { Page } from "#/components/layout/Page";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { ViewSwitch } from "#/components/lists/ViewSwitch";
import { Button } from "#/components/ui/button";
import { calendarQuery } from "#/features/activities/activityQueries";
import { CalendarAgenda } from "#/features/activities/calendar/CalendarAgenda";
import { CalendarGrid } from "#/features/activities/calendar/CalendarGrid";
import type { CalendarFilters } from "#/features/activities/calendar/calendarFilters";
import { byDay, move, periodName, weeksOf } from "#/features/activities/calendar/days";
import { Overdue } from "#/features/activities/lists/Overdue";
import { useActivityWindows } from "#/features/activities/windows/useActivityWindows";
import { useCan } from "#/features/auth/authQueries";

type Props = {
	filters: CalendarFilters;
	/** Changes only what it gets. */
	onFilter: (change: CalendarFilters) => void;
};

export function CalendarPage({ filters, onFilter }: Props) {
	const { view, person } = filters;
	const today = dayKey(new Date());
	const day = filters.day ?? today;
	const weeks = weeksOf(view, day);
	const days = weeks.flat();
	const activities = useQuery(
		calendarQuery({ first: days[0] ?? day, last: days.at(-1) ?? day, person }),
	);
	const canManage = useCan("leads.manage");
	const seesAll = useCan("leads.all");
	const people = useQuery({ ...salesPeopleQuery, enabled: seesAll }).data ?? [];
	const windows = useActivityWindows();
	const name = periodName(view, day, weeks);
	const plan = canManage ? (on: string) => windows.plan(`${on}T09:00`) : undefined;
	const go = (to: string) => onFilter({ day: to === today ? undefined : to });
	const period = view ?? "month";

	return (
		<Page
			title="Calendar"
			actions={
				canManage && (
					<Button onClick={() => windows.plan()}>
						<Plus aria-hidden />
						New task
					</Button>
				)
			}
			wide
		>
			<Overdue person={person} onOpen={windows.open} />
			<div className="flex flex-wrap items-center gap-x-4 gap-y-3">
				<div className="flex items-center gap-1">
					<Button
						variant="outline"
						size="icon"
						aria-label={`Previous ${period}`}
						onClick={() => go(move(view, day, -1))}
					>
						<ChevronLeft aria-hidden />
					</Button>
					<Button variant="outline" onClick={() => go(today)}>
						Today
					</Button>
					<Button
						variant="outline"
						size="icon"
						aria-label={`Next ${period}`}
						onClick={() => go(move(view, day, 1))}
					>
						<ChevronRight aria-hidden />
					</Button>
				</div>
				<p role="status" className="text-lg font-semibold">
					{name}
				</p>
				{seesAll && (
					<FilterSelect
						label="Person"
						value={person}
						options={people}
						onChange={(chosen) => onFilter({ person: chosen })}
					/>
				)}
				<ViewSwitch
					views={[
						{ name: "Month", icon: CalendarDays, value: undefined },
						{ name: "Week", icon: CalendarRange, value: "week" as const },
					]}
					value={view}
					onChange={(next) => onFilter({ view: next })}
				/>
			</div>
			<DataState query={activities}>
				{(items) => {
					const found = byDay(items, days);
					return (
						<div
							aria-busy={activities.isPlaceholderData}
							className="min-w-0 overflow-clip rounded-lg border bg-card aria-busy:opacity-60"
						>
							<CalendarGrid
								label={name}
								weeks={weeks}
								month={view ? undefined : day.slice(0, 7)}
								activities={found}
								onOpen={windows.open}
								onPlan={plan}
								onShowWeek={(on) => onFilter({ view: "week", day: on })}
							/>
							<CalendarAgenda activities={found} onOpen={windows.open} onPlan={plan} />
						</div>
					);
				}}
			</DataState>
			{windows.element}
		</Page>
	);
}
