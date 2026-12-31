import { useInfiniteQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { DataState } from "#/components/data/DataState";
import { Section } from "#/components/layout/Section";
import { ViewSwitch } from "#/components/lists/ViewSwitch";
import { Button } from "#/components/ui/button";
import { dueQuery } from "#/features/activities/activityQueries";
import { ActivityList } from "#/features/activities/lists/ActivityList";
import { useActivityWindows } from "#/features/activities/windows/useActivityWindows";
import { useMe } from "#/features/auth/authQueries";

type Props = {
	/** Also the next six days. */
	week?: boolean;
	/** Without it there is only today. */
	onWeek?: (week: boolean) => void;
};

/** The plan of the person who looks. */
export function DueActivities({ week = false, onWeek }: Props) {
	const activities = useInfiniteQuery(dueQuery(useMe().id, week));
	const windows = useActivityWindows();
	return (
		<Section
			title="My tasks"
			action={
				onWeek && (
					<ViewSwitch
						label="Tasks of"
						views={[
							{ name: "Day", value: false },
							{ name: "Week", value: true },
						]}
						value={week}
						onChange={onWeek}
					/>
				)
			}
		>
			<DataState
				query={activities}
				isEmpty={({ pages }) => pages[0]?.items.length === 0}
				empty={<p>Everything is done.</p>}
			>
				{({ pages }) => (
					<ActivityList
						label="My tasks"
						activities={pages.flatMap(({ items }) => items)}
						onOpen={windows.open}
						withCompany
						mine
					/>
				)}
			</DataState>
			<div className="flex flex-wrap items-center justify-between gap-2">
				{activities.hasNextPage && (
					<Button
						variant="outline"
						disabled={activities.isFetchingNextPage}
						focusableWhenDisabled
						onClick={() => activities.fetchNextPage()}
					>
						Show more
					</Button>
				)}
				<Link
					to="/calendar"
					className="ml-auto font-medium text-foreground underline-offset-4 hover:underline"
				>
					Calendar
				</Link>
			</div>
			{windows.element}
		</Section>
	);
}
