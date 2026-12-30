import { useQuery } from "@tanstack/react-query";
import type { DeliveryProjectsRow } from "#/api/generated/delivery/models";
import { deliveryNamesQuery } from "#/api/peopleQueries";
import { HistoryDialog } from "#/components/history/HistoryDialog";
import { dayText } from "#/components/moments/days";
import { PROJECT_COLUMNS } from "#/features/projects/history/projectColumns";
import { projectChangesQuery } from "#/features/projects/projectQueries";
import { statusOf } from "#/features/projects/statuses";

export function ProjectHistory({ project }: { project: DeliveryProjectsRow }) {
	const names = useQuery(deliveryNamesQuery).data;
	return (
		<HistoryDialog
			name={project.name}
			query={projectChangesQuery(project.id)}
			columns={PROJECT_COLUMNS}
			show={(column, value) => {
				const text = String(value);
				switch (column) {
					case "status":
						return statusOf(text)?.name ?? text;
					case "manager_id":
						return names?.get(text) ?? "Unknown";
					case "client_id":
						// A project never moves to another client.
						return project.clientName;
					case "starts_on":
					case "ends_on":
						return dayText(text);
					default:
						return text;
				}
			}}
		/>
	);
}
