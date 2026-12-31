import { useQuery } from "@tanstack/react-query";
import type { MarketingRequestsRow } from "#/api/generated/marketing/models";
import { dayAndTime } from "#/components/data/dates";
import { HistoryDialog } from "#/components/history/HistoryDialog";
import { dayText } from "#/components/moments/days";
import {
	FILE_COLUMNS,
	LINK_COLUMNS,
	REQUEST_COLUMNS,
} from "#/features/marketing/history/requestColumns";
import { requestChangesQuery, statusHistoryQuery } from "#/features/marketing/requestQueries";
import { channelName, kindName, statusOf } from "#/features/marketing/requests";
import { fileKindName, sizeText } from "#/features/marketing/results/results";

/** What was added to the request and deleted from it is in the same history. */
const COLUMNS = { ...REQUEST_COLUMNS, ...FILE_COLUMNS, ...LINK_COLUMNS };

export function RequestHistory({ request }: { request: MarketingRequestsRow }) {
	// Whoever ordered or took the request did it in one of these steps, so there is no need for a list of people.
	const steps = useQuery(statusHistoryQuery(request.id)).data?.items ?? [];
	return (
		<HistoryDialog
			name={request.title}
			query={requestChangesQuery(request.id)}
			columns={COLUMNS}
			show={(column, value) => {
				const text = String(value);
				switch (column) {
					case "status":
						return statusOf(text)?.name ?? text;
					case "kind":
						return kindName(text);
					case "channel":
						return channelName(text);
					case "content_type":
						return fileKindName(text);
					case "size":
						return sizeText(Number(value));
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
