import { useQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { StepHistory } from "#/components/history/StepHistory";
import { Section } from "#/components/layout/Section";
import { RequestMark } from "#/features/marketing/RequestMark";
import { statusHistoryQuery } from "#/features/marketing/requestQueries";

/** How the request got where it is, and what was to be improved. */
export function RequestStatuses({ requestId }: { requestId: string }) {
	const history = useQuery(statusHistoryQuery(requestId));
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
						mark={(status) => <RequestMark status={status} />}
					/>
				)}
			</DataState>
		</Section>
	);
}
