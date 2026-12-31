import { useInfiniteQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import type { ReactNode } from "react";
import type { CrmLeadsRow } from "#/api/generated/crm/models";
import { DataState } from "#/components/data/DataState";
import { money } from "#/components/data/money";
import { Table } from "#/components/data/Table";
import { type Action, ActionsMenu } from "#/components/layout/ActionsMenu";
import { Section } from "#/components/layout/Section";
import { Button } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { NewLeadDialog } from "#/features/leads/forms/LeadDialogs";
import { openLeadsQuery, useLeadOwner } from "#/features/leads/leadQueries";
import { LeadLink } from "#/features/leads/list/LeadList";
import { NextStep } from "#/features/leads/NextStep";
import { StageMark } from "#/features/leads/StageMark";
import { stepActions } from "#/features/leads/steps/stepActions";
import type { useLeadSteps } from "#/features/leads/steps/useLeadSteps";

type Props = {
	/** Without it there are the leads of all companies. */
	companyId: string | undefined;
	owner: string | undefined;
	/** Above the leads, e.g. a choice of the owner. */
	filter?: ReactNode;
	steps: ReturnType<typeof useLeadSteps>;
	/** What else can be done with a lead here. */
	moreActions: (lead: CrmLeadsRow) => Action[];
};

/** Leads to work on, in a table narrow enough to stand between two other columns. */
export function OpenLeads({ companyId, owner, filter, steps, moreActions }: Props) {
	const leads = useInfiniteQuery(openLeadsQuery({ companyId, ownerId: useLeadOwner(owner) }));
	const canManage = useCan("leads.manage");
	const menu = (lead: CrmLeadsRow) =>
		canManage && (
			<ActionsMenu
				label={`Actions for ${lead.title}, ${lead.companyName}`}
				actions={[...moreActions(lead), ...stepActions(lead, (step) => steps.take(lead, step))]}
			/>
		);
	return (
		<Section
			title="Open leads"
			action={
				<div className="flex min-w-0 flex-wrap items-center justify-end gap-2">
					{filter}
					{canManage && <NewLeadDialog key={companyId} companyId={companyId} />}
				</div>
			}
		>
			<DataState
				query={leads}
				isEmpty={({ pages }) => pages[0]?.items.length === 0}
				empty={<p>There are no open leads here.</p>}
			>
				{({ pages }) => {
					const rows = pages.flatMap(({ items }) => items);
					return (
						<div>
							<Table
								label="Open leads"
								head={[
									"Lead",
									"Stage",
									"Next step",
									...(canManage ? [{ name: "Actions", className: "w-16" }] : []),
								]}
							>
								{rows.map((lead) => (
									<tr key={lead.id}>
										<td>
											<div className="grid py-1">
												<LeadLink lead={lead} />
												{!companyId && <CompanyLink lead={lead} />}
												{owner === undefined && <Owner name={lead.ownerName} />}
											</div>
										</td>
										<td>
											<StageMark stage={lead.stage} />
											<div className="font-mono text-xs whitespace-nowrap">
												{money(lead.estimatedValue, lead.currencyCode)}
											</div>
										</td>
										<td>
											<NextStep lead={lead} />
										</td>
										{canManage && <td>{menu(lead)}</td>}
									</tr>
								))}
							</Table>
							<ul aria-label="Open leads" className="md:hidden">
								{rows.map((lead) => (
									<li
										key={lead.id}
										className="flex items-start gap-2 border-b py-2.5 last:border-b-0"
									>
										<div className="grid min-w-0 flex-1 gap-0.5">
											<LeadLink lead={lead} />
											{!companyId && <CompanyLink lead={lead} />}
											<span className="flex flex-wrap justify-between gap-x-3">
												<StageMark stage={lead.stage} />
												<span className="font-mono text-xs leading-5">
													{money(lead.estimatedValue, lead.currencyCode)}
												</span>
											</span>
											<NextStep lead={lead} />
										</div>
										{menu(lead)}
									</li>
								))}
							</ul>
							{leads.hasNextPage && (
								<div className="border-t py-3">
									<Button
										variant="outline"
										disabled={leads.isFetchingNextPage}
										focusableWhenDisabled
										onClick={() => leads.fetchNextPage()}
									>
										Show more
									</Button>
								</div>
							)}
						</div>
					);
				}}
			</DataState>
		</Section>
	);
}

/** Only a manager sees leads of others, so only there the name says something. */
function Owner({ name }: { name: string | null }) {
	return useCan("leads.all") && <span className="text-xs text-muted-foreground">{name}</span>;
}

function CompanyLink({ lead: { companyId, companyName } }: { lead: CrmLeadsRow }) {
	return (
		<Link
			to="/companies/$companyId"
			params={{ companyId }}
			className="wrap-anywhere underline-offset-4 hover:underline"
		>
			{companyName}
		</Link>
	);
}
