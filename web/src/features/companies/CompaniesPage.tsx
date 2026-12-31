import { useQuery } from "@tanstack/react-query";
import { namesQuery, salesPeopleQuery } from "#/api/peopleQueries";
import { DataState } from "#/components/data/DataState";
import type { Option } from "#/components/fields/SelectField";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { EmptyList } from "#/components/lists/EmptyList";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { Paging } from "#/components/lists/Paging";
import { SearchField } from "#/components/lists/SearchField";
import { useCan, useMe } from "#/features/auth/authQueries";
import { NewCompanyDialog } from "#/features/companies/CompanyDialogs";
import { CompanyCards, CompanyTable } from "#/features/companies/CompanyList";
import { type CompanyFilters, isFiltered } from "#/features/companies/companyFilters";
import { companiesQuery, companiesTotal } from "#/features/companies/companyQueries";
import { choices, useDictionaries } from "#/features/companies/dictionaryQueries";

type Props = {
	filters: CompanyFilters;
	/** Changes only what it gets, and goes back to the first page unless it gets a page. */
	onFilter: (change: CompanyFilters) => void;
};

const NO_FILTERS = {
	search: undefined,
	country: undefined,
	industry: undefined,
	size: undefined,
	responsible: undefined,
};

export function CompaniesPage({ filters, onFilter }: Props) {
	const me = useMe();
	const responsible = useResponsibleOptions(filters.responsible);
	const companies = useQuery(companiesQuery(filters, me.id));
	const { countries, industries, sizes } = useDictionaries();
	const canManage = useCan("companies.manage");
	return (
		<Page
			title="Companies"
			description="Everybody you sell to, or would like to."
			actions={canManage && <NewCompanyDialog />}
		>
			<search className="flex flex-wrap items-center gap-x-4 gap-y-3">
				<SearchField
					label="Name or tax number"
					maxLength={100}
					value={filters.search}
					onSearch={(search) => onFilter({ search })}
				/>
				<FilterSelect
					label="Responsible"
					value={filters.responsible}
					options={responsible}
					onChange={(responsible) => onFilter({ responsible })}
				/>
				<FilterSelect
					label="Industry"
					value={filters.industry}
					options={choices(industries, filters.industry)}
					onChange={(industry) => onFilter({ industry })}
				/>
				<FilterSelect
					label="Country"
					value={filters.country}
					options={choices(countries, filters.country)}
					onChange={(country) => onFilter({ country })}
				/>
				<FilterSelect
					label="Employees"
					value={filters.size}
					options={choices(sizes, filters.size)}
					onChange={(size) => onFilter({ size })}
				/>
			</search>
			<DataState
				query={companies}
				isEmpty={({ items }) => items.length === 0}
				empty={
					<EmptyList
						page={filters.page}
						filtered={isFiltered(filters)}
						noMatch="No companies match these filters."
						nothing="There are no companies yet."
						onFirstPage={() => onFilter({ page: undefined })}
						onClear={() => onFilter(NO_FILTERS)}
					/>
				}
			>
				{({ items, hasMore }) => (
					<>
						<Panel busy={companies.isPlaceholderData}>
							<CompanyTable
								companies={items}
								filters={filters}
								onSort={(change) => onFilter(change)}
							/>
							<CompanyCards companies={items} />
						</Panel>
						<Paging
							page={filters.page}
							rows={items.length}
							hasMore={hasMore}
							total={companiesTotal(filters, me.id)}
							onPage={(page) => onFilter({ page })}
						/>
					</>
				)}
			</DataState>
		</Page>
	);
}

/** Everybody sees all the companies, so also whose they are. */
function useResponsibleOptions(current: string | undefined): Option[] {
	const people = useQuery(salesPeopleQuery).data ?? [];
	const names = useQuery(namesQuery).data;
	const options = [
		{ value: "me", name: "My companies" },
		{ value: "none", name: "Nobody" },
		...people,
	];
	// The address may have somebody who has left sales, and their companies stay with them.
	return !current || options.some(({ value }) => value === current)
		? options
		: [...options, { value: current, name: names?.get(current) ?? "Unknown" }];
}
