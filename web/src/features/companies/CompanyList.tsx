import { Link } from "@tanstack/react-router";
import type { CrmCompaniesRow } from "#/api/generated/crm/models";
import { day } from "#/components/data/dates";
import { None } from "#/components/data/None";
import { DataTable } from "#/components/lists/DataTable";
import { Avatar } from "#/components/people/Avatar";
import { ClientMark } from "#/features/companies/ClientMark";
import { type CompanyFilters, sortChange, sortedBy } from "#/features/companies/companyFilters";

type Props = { companies: CrmCompaniesRow[] };

type TableProps = Props & { filters: CompanyFilters; onSort: (change: CompanyFilters) => void };

/** Columns that are only on a wide screen. */
const WIDE = "max-xl:hidden";

export function CompanyTable({ companies, filters, onSort }: TableProps) {
	const sort = (column: Parameters<typeof sortedBy>[1]) => ({
		sorted: sortedBy(filters, column),
		onSort: () => onSort(sortChange(filters, column)),
	});
	return (
		<DataTable
			label="Companies"
			rows={companies}
			nameOf={({ name }) => name}
			addressOf={({ id }) => `/companies/${id}`}
			columns={[
				{
					name: "Name",
					sort: sort("name"),
					cellClass: "wrap-anywhere",
					cell: (company) => (
						<span className="flex items-center gap-2.5">
							<Avatar name={company.name} size="small" square />
							<CompanyLink company={company} />
						</span>
					),
					text: ({ name }) => name,
				},
				{
					name: "Tax number",
					cellClass: "font-mono text-xs whitespace-nowrap",
					cell: ({ taxId }) => taxId ?? <None />,
					text: ({ taxId }) => taxId,
				},
				{
					name: "Industry",
					className: "max-lg:hidden",
					sort: sort("industryName"),
					cell: ({ industryName }) => industryName ?? <None />,
					text: ({ industryName }) => industryName,
				},
				{
					name: "Employees",
					className: WIDE,
					cellClass: "font-mono text-xs",
					cell: ({ sizeName }) => sizeName ?? <None />,
					text: ({ sizeName }) => sizeName,
				},
				{
					name: "Country",
					className: WIDE,
					sort: sort("countryName"),
					cell: ({ countryName }) => countryName,
					text: ({ countryName }) => countryName,
				},
				{
					name: "Responsible",
					sort: sort("responsibleName"),
					cell: ({ responsibleName }) => responsibleName ?? <None />,
					text: ({ responsibleName }) => responsibleName,
				},
				{
					name: "Client",
					sort: sort("clientSince"),
					cell: ({ clientSince }) => <ClientMark since={clientSince} />,
					text: ({ clientSince }) => clientSince && day(clientSince),
				},
			]}
		/>
	);
}

export function CompanyCards({ companies }: Props) {
	return (
		<ul aria-label="Companies" className="md:hidden">
			{companies.map((company) => (
				<li key={company.id} className="grid gap-0.5 border-b py-2.5 last:border-b-0">
					<CompanyLink company={company} />
					<span className="text-muted-foreground">
						{[company.industryName, company.countryName].filter(Boolean).join(", ")}
					</span>
					{company.taxId && <span className="font-mono text-xs">{company.taxId}</span>}
					<span className="text-muted-foreground">
						Responsible: {company.responsibleName ?? <None />}
					</span>
					<ClientMark since={company.clientSince} />
				</li>
			))}
		</ul>
	);
}

function CompanyLink({ company: { id, name } }: { company: CrmCompaniesRow }) {
	return (
		<Link
			to="/companies/$companyId"
			params={{ companyId: id }}
			className="font-medium text-foreground underline-offset-4 hover:underline max-md:py-1.5"
		>
			{name}
		</Link>
	);
}
