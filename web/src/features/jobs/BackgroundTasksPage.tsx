import { useQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { Page } from "#/components/layout/Page";
import { Section } from "#/components/layout/Section";
import { FailedTasks } from "#/features/jobs/FailedTasks";
import { failedTasksQuery, taskKindsQuery } from "#/features/jobs/jobQueries";
import { TaskKinds } from "#/features/jobs/TaskKinds";

/** What the system does by itself after a click, e.g. drawing a PDF or sending a mail. */
export function BackgroundTasksPage() {
	const kinds = useQuery(taskKindsQuery);
	const failed = useQuery(failedTasksQuery);
	return (
		<Page title="Background tasks" narrow>
			<Section title="Kinds of tasks">
				<DataState query={kinds}>{(items) => <TaskKinds kinds={items} />}</DataState>
			</Section>
			<Section title="Failed tasks">
				<DataState
					query={failed}
					isEmpty={({ items }) => items.length === 0}
					empty={<p className="md:py-4">No task has failed.</p>}
				>
					{({ items, hasMore }) => <FailedTasks tasks={items} hasMore={hasMore} />}
				</DataState>
			</Section>
		</Page>
	);
}
