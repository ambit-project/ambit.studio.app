import { useQuery } from "@tanstack/react-query";
import type { PresalesProspectsRow } from "#/api/generated/presales/models";
import { prospectPeopleQuery } from "#/api/peopleQueries";
import { HistoryDialog } from "#/components/history/HistoryDialog";
import { PROSPECT_COLUMNS } from "#/features/prospects/history/prospectColumns";
import { prospectChangesQuery } from "#/features/prospects/prospectQueries";
import { statusOf, temperatureOf } from "#/features/prospects/prospects";

export function ProspectHistory({ prospect }: { prospect: PresalesProspectsRow }) {
	const people = useQuery(prospectPeopleQuery).data;
	const nameOf = (id: string) =>
		people?.find(({ value }) => value === id)?.name ??
		// Somebody who no longer works in sales.
		(id === prospect.takerId ? prospect.takerName : undefined) ??
		"Unknown";
	return (
		<HistoryDialog
			name={prospect.name}
			query={prospectChangesQuery(prospect.id)}
			columns={PROSPECT_COLUMNS}
			show={(column, value) => {
				const text = String(value);
				switch (column) {
					case "status":
						return statusOf(text)?.name ?? text;
					case "temperature":
						return temperatureOf(text)?.name ?? text;
					case "taker_id":
						return nameOf(text);
					case "company_id":
						// Its name is only for those who may see companies.
						return "In the CRM";
					default:
						return text;
				}
			}}
		/>
	);
}
