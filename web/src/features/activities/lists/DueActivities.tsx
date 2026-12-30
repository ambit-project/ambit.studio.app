import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { DataState } from "#/components/data/DataState";
import { Section } from "#/components/layout/Section";
import { buttonVariants } from "#/components/ui/button";
import { dueQuery } from "#/features/activities/activityQueries";
import { ActivityList } from "#/features/activities/lists/ActivityList";
import { useActivityWindows } from "#/features/activities/windows/useActivityWindows";
import { useMe } from "#/features/auth/authQueries";

/** The first tasks of the person who looks, for the home page. */
export function DueActivities() {
	const activities = useQuery(dueQuery(useMe().id));
	const windows = useActivityWindows();
	return (
		<Section
			title="My tasks until the end of today"
			action={
				<Link to="/calendar" className={buttonVariants({ variant: "outline" })}>
					Calendar
				</Link>
			}
		>
			<DataState query={activities}>
				{({ items, hasMore }) => (
					<>
						{items.length === 0 ? (
							<p>Everything is done.</p>
						) : (
							<ActivityList label="My tasks" activities={items} onOpen={windows.open} withCompany />
						)}
						{hasMore && (
							<p className="text-muted-foreground">There are more of them in the calendar.</p>
						)}
					</>
				)}
			</DataState>
			{windows.element}
		</Section>
	);
}
