import { useQuery } from "@tanstack/react-query";
import { TriangleAlert } from "lucide-react";
import { Panel } from "#/components/layout/Panel";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { type Activity, overdueQuery } from "#/features/activities/activityQueries";
import { ActivityList } from "#/features/activities/lists/ActivityList";

type Props = { person: string | undefined; onOpen: (activity: Activity) => void };

/** One line above the calendar, and nothing when everything is done in time. */
export function Overdue({ person, onOpen }: Props) {
	const { data, error } = useQuery(overdueQuery(person));
	if (error) {
		return <ErrorAlert error={error} />;
	}
	if (!data?.items.length) {
		return null;
	}
	const { items, hasMore } = data;
	return (
		<Panel className="py-2.5">
			<details>
				<summary className="cursor-pointer font-medium">
					<span className="ml-1 inline-flex items-center gap-1.5 text-warning-strong">
						<TriangleAlert className="size-4" aria-hidden />
						Overdue ({items.length}
						{hasMore && "+"})
					</span>
				</summary>
				<div className="pt-3">
					<ActivityList label="Overdue" activities={items} onOpen={onOpen} withCompany />
				</div>
			</details>
		</Panel>
	);
}
