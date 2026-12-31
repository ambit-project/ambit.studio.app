import { useQuery } from "@tanstack/react-query";
import type { MarketingRequestsRow } from "#/api/generated/marketing/models";
import { dayAndTime } from "#/components/data/dates";
import { HistoryDialog } from "#/components/history/HistoryDialog";
import { dayText } from "#/components/moments/days";
import { REQUEST_COLUMNS } from "#/features/marketing/history/requestColumns";
import { requestChangesQuery, statusHistoryQuery } from "#/features/marketing/requestQueries";
import { channelName, kindName, statusOf } from "#/features/marketing/requests";

export function RequestHistory({ request }: { request: MarketingRequestsRow }) {
	// Whoever ordered or took the request did it in one of these steps, so there is no need for a list of people.
	const steps = useQuery(statusHistoryQuery(request.id)).data?.items ?? [];
	return (
		<HistoryDialog
			name={request.title}
			query={requestChangesQuery(request.id)}
			columns={REQUEST_COLUMNS}
			show={(column, value) => {
				const text = String(value);
				switch (column) {
					case "status":
						return statusOf(text)?.name ?? text;
					case "kind":
						return kindName(text);
					case "channel":
						return channelName(text);
					case "ordered_by":
					case "assignee_id":
						return steps.find(({ actorId }) => actorId === text)?.actorName ?? "Unknown";
					case "due_on":
						return dayText(text);
					case "closed_at":
						return dayAndTime(text);
					default:
						return text;
				}
			}}
		/>
	);
}
