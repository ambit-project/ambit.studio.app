import { useQuery } from "@tanstack/react-query";
import { Plus } from "lucide-react";
import { DataState } from "#/components/data/DataState";
import { Section } from "#/components/layout/Section";
import { Button } from "#/components/ui/button";
import { type About, activitiesAboutQuery } from "#/features/activities/activityQueries";
import { ActivityList } from "#/features/activities/lists/ActivityList";
import { useActivityWindows } from "#/features/activities/windows/useActivityWindows";
import { useCan } from "#/features/auth/authQueries";

/** What is planned about a lead or a company, and what has been done. */
export function ActivitiesAbout({ about }: { about: About }) {
	const activities = useQuery(activitiesAboutQuery(about));
	const windows = useActivityWindows(about);
	const canManage = useCan("leads.manage");
	return (
		<Section
			title="Tasks"
			action={
				canManage && (
					<Button variant="outline" onClick={() => windows.plan()}>
						<Plus aria-hidden />
						{"leadId" in about ? "Plan next step" : "New task"}
					</Button>
				)
			}
		>
			<DataState query={activities}>
				{({ items }) => {
					// The nearest first, but the last thing done first.
					const open = items.filter(({ doneAt }) => !doneAt).reverse();
					const done = items.filter(({ doneAt }) => doneAt);
					return (
						<>
							{open.length === 0 && <p>Nothing is planned.</p>}
							{/* Also without anything to do, because it says that the last one is done. */}
							<ActivityList label="To do" activities={open} onOpen={windows.open} />
							{done.length > 0 && (
								<details>
									<summary className="w-fit cursor-pointer font-semibold">
										Done ({done.length})
									</summary>
									<div className="pt-3">
										<ActivityList label="Done" activities={done} onOpen={windows.open} />
									</div>
								</details>
							)}
						</>
					);
				}}
			</DataState>
			{windows.element}
		</Section>
	);
}
