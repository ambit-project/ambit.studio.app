import { useQuery } from "@tanstack/react-query";
import { ChevronLeft, ChevronRight } from "lucide-react";
import { useRef } from "react";
import { namesQuery } from "#/api/peopleQueries";
import { ACTION_KINDS, type ActionKind, ALL_KINDS } from "#/components/data/actionKinds";
import { DataState } from "#/components/data/DataState";
import { dayInPoland } from "#/components/data/dates";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { ViewSwitch } from "#/components/lists/ViewSwitch";
import { Button } from "#/components/ui/button";
import type { ActivityFilters } from "#/features/actions/report/activityFilters";
import { DoneList } from "#/features/actions/report/DoneList";
import { periodOf } from "#/features/actions/report/periods";
import { workQuery } from "#/features/actions/report/reportQueries";
import { WorkRows } from "#/features/actions/report/WorkRows";
import { useCan, useMe } from "#/features/auth/authQueries";

type Props = {
	filters: ActivityFilters;
	/** Changes only what it gets. */
	onFilter: (change: ActivityFilters) => void;
};

/** How much people in sales do, next to the same time before, and what exactly. */
export function ActivityPage({ filters, onFilter }: Props) {
	const { period: length = "week", person, kind } = filters;
	const today = dayInPoland(new Date());
	const period = periodOf(length, filters.day ?? today);
	const seesAll = useCan("leads.all");
	const me = useMe().id;
	const work = useQuery(workQuery(period));
	const people = (work.data ?? []).map(({ userId, userName }) => ({
		value: userId,
		name: userName,
	}));
	// Somebody who no longer sells is not in every period.
	const missing = person !== undefined && !people.some(({ value }) => value === person);
	const names = useQuery({ ...namesQuery, enabled: seesAll && missing }).data;
	if (missing) {
		people.push({ value: person, name: names?.get(person) ?? "…" });
	}
	const list = useRef<HTMLDivElement>(null);
	// The present period has no day in the address, so a link to it is always about the present.
	const go = (day: string) => onFilter({ day: periodOf(length, day).isFinished ? day : undefined });
	return (
		<Page title="Sales activity" narrow>
			<div className="flex flex-wrap items-center gap-x-4 gap-y-3">
				<div className="flex items-center gap-1">
					<Button
						variant="outline"
						size="icon"
						aria-label={`Previous ${length}`}
						onClick={() => go(period.before)}
					>
						<ChevronLeft aria-hidden />
					</Button>
					<p role="status" className="px-2 text-lg font-semibold">
						{period.name}
						{!period.isFinished && (
							<span className="text-sm font-normal text-muted-foreground"> so far</span>
						)}
					</p>
					<Button
						variant="outline"
						size="icon"
						aria-label={`Next ${length}`}
						disabled={period.after > today}
						focusableWhenDisabled
						onClick={() => go(period.after)}
					>
						<ChevronRight aria-hidden />
					</Button>
				</div>
				<p className="text-muted-foreground">
					{seesAll ? "Work of everybody" : "Your work"}, next to the {length} before.
				</p>
				<ViewSwitch
					label="Period"
					views={[
						{ name: "Day", value: "day" },
						{ name: "Week", value: undefined },
						{ name: "Month", value: "month" },
					]}
					value={filters.period}
					onChange={(next) => onFilter({ period: next })}
				/>
			</div>
			<DataState
				query={work}
				isEmpty={(rows) => rows.length === 0}
				empty={<p>Nobody works in sales.</p>}
			>
				{(rows) => (
					<Panel busy={work.isPlaceholderData} className="p-0">
						<WorkRows
							people={rows}
							isFinished={period.isFinished}
							chosen={{ person: seesAll ? person : me, kind }}
							onChoose={(next) => {
								onFilter({ person: seesAll ? next.person : undefined, kind: next.kind });
								// On a phone the list is far below, and nothing would seem to happen.
								if (window.matchMedia("(max-width: 767px)").matches) {
									list.current?.scrollIntoView();
								}
							}}
						/>
					</Panel>
				)}
			</DataState>
			<DoneList
				ref={list}
				period={period}
				// A sales person also sees what others did about their leads, but that is not their work.
				person={seesAll ? person : me}
				kind={kind}
				filters={
					<div className="flex min-w-0 flex-wrap items-center justify-end gap-x-4 gap-y-2">
						{seesAll && (
							<FilterSelect
								label="Person"
								value={person}
								options={people}
								onChange={(next) => onFilter({ person: next })}
							/>
						)}
						<FilterSelect
							label="Kind"
							value={kind}
							options={ALL_KINDS.map((value) => ({ value, name: ACTION_KINDS[value].name }))}
							onChange={(next) => onFilter({ kind: next as ActionKind | undefined })}
						/>
					</div>
				}
			/>
		</Page>
	);
}
