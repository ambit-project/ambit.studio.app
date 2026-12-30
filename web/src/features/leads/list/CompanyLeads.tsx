import { useQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { money } from "#/components/data/money";
import { Table } from "#/components/data/Table";
import { Section } from "#/components/layout/Section";
import { useCan } from "#/features/auth/authQueries";
import { NewLeadDialog } from "#/features/leads/forms/LeadDialogs";
import { companyLeadsQuery } from "#/features/leads/leadQueries";
import { LeadCards, LeadLink } from "#/features/leads/list/LeadList";
import { NextStep } from "#/features/leads/NextStep";
import { StageMark } from "#/features/leads/StageMark";

export function CompanyLeads({ companyId }: { companyId: string }) {
	const leads = useQuery(companyLeadsQuery(companyId));
	const canManage = useCan("leads.manage");
	const seesAll = useCan("leads.all");
	return (
		<Section title="Leads" action={canManage && <NewLeadDialog companyId={companyId} />}>
			<DataState
				query={leads}
				isEmpty={({ items }) => items.length === 0}
				// Somebody else may have one here, and the database does not say so.
				empty={<p>{seesAll ? "There are no leads yet." : "You have no leads here."}</p>}
			>
				{({ items }) => (
					<div>
						<Table
							label="Leads"
							head={[
								"Title",
								"Stage",
								{ name: "Net value", className: "text-right" },
								"Next step",
								"Owner",
							]}
						>
							{items.map((lead) => (
								<tr key={lead.id}>
									<td className="wrap-anywhere">
										<LeadLink lead={lead} />
									</td>
									<td>
										<StageMark stage={lead.stage} />
									</td>
									<td className="text-right font-mono text-xs whitespace-nowrap">
										{money(lead.estimatedValue, lead.currencyCode)}
									</td>
									<td>
										<NextStep lead={lead} />
									</td>
									<td>{lead.ownerName}</td>
								</tr>
							))}
						</Table>
						<LeadCards leads={items} />
					</div>
				)}
			</DataState>
		</Section>
	);
}
