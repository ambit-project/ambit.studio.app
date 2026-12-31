import { Link } from "@tanstack/react-router";
import type { PresalesProspectsRow } from "#/api/generated/presales/models";
import { websiteLink } from "#/components/data/ContactLinks";
import { day } from "#/components/data/dates";
import { None } from "#/components/data/None";
import { DataTable } from "#/components/lists/DataTable";
import { ProspectStatus, TemperatureMark } from "#/features/prospects/ProspectMarks";
import { type ProspectFilters, sortChange, sortedBy } from "#/features/prospects/prospectFilters";
import { statusOf, temperatureOf } from "#/features/prospects/prospects";

type Props = { prospects: PresalesProspectsRow[] };

type TableProps = Props & { filters: ProspectFilters; onSort: (change: ProspectFilters) => void };

/** Columns that are only on a wide screen. */
const WIDE = "max-xl:hidden";

export function ProspectTable({ prospects, filters, onSort }: TableProps) {
	const sort = (column: Parameters<typeof sortedBy>[1]) => ({
		sorted: sortedBy(filters, column),
		onSort: () => onSort(sortChange(filters, column)),
	});
	return (
		<DataTable
			label="Prospects"
			rows={prospects}
			nameOf={({ name }) => name}
			addressOf={({ id }) => `/prospects/${id}`}
			columns={[
				{
					name: "Company",
					sort: sort("name"),
					cellClass: "wrap-anywhere",
					cell: (prospect) => <ProspectLink prospect={prospect} />,
					text: ({ name }) => name,
				},
				{
					name: "Hot or cold",
					sort: sort("temperature"),
					cell: ({ temperature }) => <TemperatureMark temperature={temperature} />,
					text: ({ temperature }) => temperatureOf(temperature).name,
				},
				{
					name: "Status",
					cell: ({ status }) => <ProspectStatus status={status} />,
					text: ({ status }) => statusOf(status).name,
				},
				{
					name: "Website",
					className: WIDE,
					cell: ({ website }) => websiteLink(website) ?? <None />,
					text: ({ website }) => website,
				},
				{
					name: "Tax number",
					className: WIDE,
					cellClass: "font-mono text-xs",
					cell: ({ taxId }) => taxId ?? <None />,
					text: ({ taxId }) => taxId,
				},
				{
					name: "Taken by",
					sort: sort("takerName"),
					cell: ({ takerName }) => takerName ?? <None />,
					text: ({ takerName }) => takerName,
				},
				{
					name: "Added",
					cellClass: "whitespace-nowrap font-mono text-xs",
					cell: ({ createdAt }) => <time dateTime={createdAt}>{day(createdAt)}</time>,
					text: ({ createdAt }) => createdAt,
				},
			]}
		/>
	);
}

export function ProspectCards({ prospects }: Props) {
	return (
		<ul aria-label="Prospects" className="md:hidden">
			{prospects.map((prospect) => (
				<li key={prospect.id} className="grid gap-1 border-b py-2.5 last:border-b-0">
					<ProspectLink prospect={prospect} />
					<span className="flex flex-wrap items-center gap-1.5">
						<TemperatureMark temperature={prospect.temperature} />
						<ProspectStatus status={prospect.status} />
					</span>
					{prospect.takerName && (
						<span className="wrap-anywhere text-muted-foreground">
							Taken by {prospect.takerName}
						</span>
					)}
				</li>
			))}
		</ul>
	);
}

function ProspectLink({ prospect: { id, name } }: { prospect: PresalesProspectsRow }) {
	return (
		<Link
			to="/prospects/$prospectId"
			params={{ prospectId: id }}
			className="font-medium text-foreground underline-offset-4 hover:underline max-md:py-1.5"
		>
			{name}
		</Link>
	);
}
