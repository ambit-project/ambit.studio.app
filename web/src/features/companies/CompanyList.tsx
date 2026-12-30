import { Link } from "@tanstack/react-router";
import type { CrmCompaniesRow } from "#/api/generated/crm/models";
import { None } from "#/components/data/None";
import { Table } from "#/components/data/Table";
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
		<Table
			label="Companies"
			head={[
				{ name: "Name", sort: sort("name") },
				"Tax number",
				{ name: "Industry", className: "max-lg:hidden", sort: sort("industryName") },
				{ name: "Employees", className: WIDE },
				{ name: "Country", className: WIDE, sort: sort("countryName") },
				{ name: "Client", sort: sort("clientSince") },
			]}
		>
			{companies.map((company) => (
				<tr key={company.id}>
					<td className="wrap-anywhere">
						<CompanyLink company={company} />
					</td>
					<td className="font-mono text-xs whitespace-nowrap">{company.taxId ?? <None />}</td>
					<td className="max-lg:hidden">{company.industryName ?? <None />}</td>
					<td className={`${WIDE} font-mono text-xs`}>{company.sizeName ?? <None />}</td>
					<td className={WIDE}>{company.countryName}</td>
					<td>
						<ClientMark since={company.clientSince} />
					</td>
				</tr>
			))}
		</Table>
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
			className="font-semibold text-primary underline-offset-4 hover:underline max-md:py-1.5"
		>
			{name}
		</Link>
	);
}
