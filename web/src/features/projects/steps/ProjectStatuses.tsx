import { useQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { StepHistory } from "#/components/history/StepHistory";
import { Section } from "#/components/layout/Section";
import { ProjectMark } from "#/features/projects/ProjectMark";
import { statusHistoryQuery } from "#/features/projects/projectQueries";

/** How the project got where it is. */
export function ProjectStatuses({ projectId }: { projectId: string }) {
	const history = useQuery(statusHistoryQuery(projectId));
	return (
		<Section title="Statuses">
			<DataState query={history}>
				{({ items }) => (
					<StepHistory
						label="History of statuses"
						steps={items.map(({ fromStatus, toStatus, ...step }) => ({
							...step,
							from: fromStatus,
							to: toStatus,
						}))}
						mark={(status) => <ProjectMark status={status} />}
					/>
				)}
			</DataState>
		</Section>
	);
}
