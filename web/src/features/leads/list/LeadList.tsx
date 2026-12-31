import { Link } from "@tanstack/react-router";
import type { CrmLeadsRow } from "#/api/generated/crm/models";
import { day } from "#/components/data/dates";
import { money } from "#/components/data/money";
import { DataTable } from "#/components/lists/DataTable";
import { Avatar } from "#/components/people/Avatar";
import { type LeadFilters, sortChange, sortedBy } from "#/features/leads/leadFilters";
import { NextStep } from "#/features/leads/NextStep";
import { StageMark } from "#/features/leads/StageMark";
import { stageOf } from "#/features/leads/stages";

type Props = { leads: CrmLeadsRow[] };

type TableProps = Props & { filters: LeadFilters; onSort: (change: LeadFilters) => void };

/** Columns that are only on a wide screen. */
const WIDE = "max-xl:hidden";

const LINK = "text-foreground underline-offset-4 hover:underline";

export function LeadTable({ leads, filters, onSort }: TableProps) {
	const sort = (column: Parameters<typeof sortedBy>[1]) => ({
		sorted: sortedBy(filters, column),
		onSort: () => onSort(sortChange(filters, column)),
	});
	return (
		<DataTable
			label="Leads"
			rows={leads}
			nameOf={({ title, companyName }) => `${title}, ${companyName}`}
			addressOf={({ id }) => `/leads/${id}`}
			columns={[
				{
					name: "Title",
					sort: sort("title"),
					cellClass: "wrap-anywhere",
					cell: (lead) => <LeadLink lead={lead} />,
					text: ({ title }) => title,
				},
				{
					name: "Company",
					sort: sort("companyName"),
					cellClass: "wrap-anywhere",
					cell: ({ companyId, companyName }) => (
						<span className="flex items-center gap-2.5">
							<Avatar name={companyName} size="small" square />
							<Link to="/companies/$companyId" params={{ companyId }} className={LINK}>
								{companyName}
							</Link>
						</span>
					),
					text: ({ companyName }) => companyName,
				},
				{
					name: "Stage",
					cell: ({ stage }) => <StageMark stage={stage} />,
					text: ({ stage }) => stageOf(stage).name,
				},
				{
					name: "Net value",
					className: "text-right",
					cellClass: "font-mono text-xs whitespace-nowrap",
					cell: ({ estimatedValue, currencyCode }) => money(estimatedValue, currencyCode),
					text: ({ estimatedValue, currencyCode }) => `${estimatedValue} ${currencyCode}`,
				},
				{
					name: "Next step",
					sort: sort("nextStepAt"),
					cellClass: "whitespace-nowrap",
					cell: (lead) => <NextStep lead={lead} />,
					text: ({ nextStepAt }) => nextStepAt && day(nextStepAt),
				},
				{
					name: "Owner",
					className: WIDE,
					sort: sort("ownerName"),
					cellClass: "whitespace-nowrap",
					cell: ({ ownerName }) => ownerName,
					text: ({ ownerName }) => ownerName,
				},
				{
					name: "Created",
					className: WIDE,
					sort: sort("createdAt"),
					cellClass: "font-mono text-xs",
					cell: ({ createdAt }) => <time dateTime={createdAt}>{day(createdAt)}</time>,
					text: ({ createdAt }) => day(createdAt),
				},
			]}
		/>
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
			className={`${LINK} font-medium max-md:py-1.5`}
		>
			{title}
		</Link>
	);
}
