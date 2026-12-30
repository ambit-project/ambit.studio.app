import { useQuery } from "@tanstack/react-query";
import type { CrmLeadsRow } from "#/api/generated/crm/models";
import { namesQuery } from "#/api/peopleQueries";
import { dayAndTime } from "#/components/data/dates";
import { amount } from "#/components/data/money";
import { HistoryDialog } from "#/components/history/HistoryDialog";
import { LEAD_COLUMNS } from "#/features/leads/history/leadColumns";
import { leadChangesQuery } from "#/features/leads/leadQueries";
import { stageOf } from "#/features/leads/stages";

export function LeadHistory({ lead }: { lead: CrmLeadsRow }) {
	const names = useQuery(namesQuery).data;
	return (
		<HistoryDialog
			name={lead.title}
			query={leadChangesQuery(lead.id)}
			columns={LEAD_COLUMNS}
			show={(column, value) => {
				const text = String(value);
				switch (column) {
					case "stage":
						return stageOf(text)?.name ?? text;
					case "owner_id":
						return names?.get(text) ?? "Unknown";
					case "company_id":
						// A lead never moves to another company.
						return lead.companyName;
					case "closed_at":
						return dayAndTime(text);
					case "estimated_value":
						return amount(Number(value));
					default:
						return text;
				}
			}}
		/>
	);
}
