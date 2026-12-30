import { Link } from "@tanstack/react-router";
import type { CrmLeadsRow } from "#/api/generated/crm/models";
import { day } from "#/components/data/dates";
import { money } from "#/components/data/money";
import { Table } from "#/components/data/Table";
import { type LeadFilters, sortChange, sortedBy } from "#/features/leads/leadFilters";
import { NextStep } from "#/features/leads/NextStep";
import { StageMark } from "#/features/leads/StageMark";

type Props = { leads: CrmLeadsRow[] };

type TableProps = Props & { filters: LeadFilters; onSort: (change: LeadFilters) => void };

/** Columns that are only on a wide screen. */
const WIDE = "max-xl:hidden";

const LINK = "text-primary underline-offset-4 hover:underline";

export function LeadTable({ leads, filters, onSort }: TableProps) {
	const sort = (column: Parameters<typeof sortedBy>[1]) => ({
		sorted: sortedBy(filters, column),
		onSort: () => onSort(sortChange(filters, column)),
	});
	return (
		<Table
			label="Leads"
			head={[
				{ name: "Title", sort: sort("title") },
				{ name: "Company", sort: sort("companyName") },
				"Stage",
				{ name: "Net value", className: "text-right" },
				{ name: "Next step", sort: sort("nextStepAt") },
				{ name: "Owner", className: WIDE, sort: sort("ownerName") },
				{ name: "Created", className: WIDE, sort: sort("createdAt") },
			]}
		>
			{leads.map((lead) => (
				<tr key={lead.id}>
					<td className="wrap-anywhere">
						<LeadLink lead={lead} />
					</td>
					<td className="wrap-anywhere">
						<Link
							to="/companies/$companyId"
							params={{ companyId: lead.companyId }}
							className={LINK}
						>
							{lead.companyName}
						</Link>
					</td>
					<td>
						<StageMark stage={lead.stage} />
					</td>
					<td className="text-right font-mono text-xs whitespace-nowrap">
						{money(lead.estimatedValue, lead.currencyCode)}
					</td>
					<td className="whitespace-nowrap">
						<NextStep lead={lead} />
					</td>
					<td className={`${WIDE} whitespace-nowrap`}>{lead.ownerName}</td>
					<td className={`${WIDE} font-mono text-xs`}>
						<time dateTime={lead.createdAt}>{day(lead.createdAt)}</time>
					</td>
				</tr>
			))}
		</Table>
	);
}

export function LeadCards({ leads }: Props) {
	return (
		<ul aria-label="Leads" className="md:hidden">
			{leads.map((lead) => (
				<li key={lead.id} className="grid gap-0.5 border-b py-2.5 last:border-b-0">
					<LeadLink lead={lead} />
					<span className="wrap-anywhere">{lead.companyName}</span>
					<span className="flex flex-wrap justify-between gap-x-3">
						<StageMark stage={lead.stage} />
						<span className="font-mono text-xs leading-5">
							{money(lead.estimatedValue, lead.currencyCode)}
						</span>
					</span>
					{!lead.closedAt && <NextStep lead={lead} />}
				</li>
			))}
		</ul>
	);
}

export function LeadLink({ lead: { id, title } }: { lead: CrmLeadsRow }) {
	return (
		<Link
			to="/leads/$leadId"
			params={{ leadId: id }}
			className={`${LINK} font-semibold max-md:py-1.5`}
		>
			{title}
		</Link>
	);
}
