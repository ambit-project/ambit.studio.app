import { useQuery } from "@tanstack/react-query";
import { prospectPeopleQuery } from "#/api/peopleQueries";
import { DataState } from "#/components/data/DataState";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { EmptyList } from "#/components/lists/EmptyList";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { Paging } from "#/components/lists/Paging";
import { SearchField } from "#/components/lists/SearchField";
import { useCan } from "#/features/auth/authQueries";
import { NewProspectDialog } from "#/features/prospects/forms/ProspectDialogs";
import { ProspectCards, ProspectTable } from "#/features/prospects/list/ProspectList";
import { isFiltered, type ProspectFilters } from "#/features/prospects/prospectFilters";
import { prospectsQuery, prospectsTotal } from "#/features/prospects/prospectQueries";
import { STATUSES, TEMPERATURE_OPTIONS } from "#/features/prospects/prospects";

type Props = {
	filters: ProspectFilters;
	/** Changes only what it gets, and goes back to the first page unless it gets a page. */
	onFilter: (change: ProspectFilters) => void;
};

const NO_FILTERS = {
	search: undefined,
	status: undefined,
	temperature: undefined,
	taker: undefined,
	author: undefined,
};

/** What the list shows when the address says nothing. */
const OPEN = "open";

const STATUS_OPTIONS = [
	{ value: OPEN, name: "New and taken" },
	...Object.entries(STATUSES).map(([value, { name }]) => ({ value, name })),
];

export function ProspectsPage({ filters, onFilter }: Props) {
	const prospects = useQuery(prospectsQuery(filters));
	const people = useQuery(prospectPeopleQuery).data ?? [];
	const adds = useCan("prospects.add");
	return (
		<Page
			title="Prospects"
			description="Companies that pre-sales has found. Sales takes them and adds them to the CRM."
			actions={adds && <NewProspectDialog />}
		>
			<search className="flex flex-wrap items-center gap-x-4 gap-y-3">
				<SearchField
					label="Name or tax number"
					maxLength={100}
					value={filters.search}
					onSearch={(search) => onFilter({ search })}
				/>
				<FilterSelect
					label="Hot or cold"
					value={filters.temperature}
					options={TEMPERATURE_OPTIONS}
					onChange={(temperature) =>
						onFilter({ temperature: temperature as ProspectFilters["temperature"] })
					}
				/>
				<FilterSelect
					label="Status"
					value={filters.status === "all" ? undefined : (filters.status ?? OPEN)}
					options={STATUS_OPTIONS}
					onChange={(status = "all") =>
						onFilter({
							status: status === OPEN ? undefined : (status as ProspectFilters["status"]),
						})
					}
				/>
				<FilterSelect
					label="Taken by"
					value={filters.taker}
					options={people.filter(({ canTake }) => canTake)}
					onChange={(taker) => onFilter({ taker })}
				/>
				<FilterSelect
					label="Added by"
					value={filters.author}
					options={people.filter(({ canTake }) => !canTake)}
					onChange={(author) => onFilter({ author })}
				/>
			</search>
			<DataState
				query={prospects}
				isEmpty={({ items }) => items.length === 0}
				empty={
					<EmptyList
						page={filters.page}
						filtered={isFiltered(filters)}
						noMatch="No prospects match these filters."
						nothing={
							filters.status === "all"
								? "There are no prospects yet."
								: "There are no new or taken prospects."
						}
						onFirstPage={() => onFilter({ page: undefined })}
						onClear={() => onFilter(NO_FILTERS)}
					/>
				}
			>
				{({ items, hasMore }) => (
					<>
						<Panel busy={prospects.isPlaceholderData}>
							<ProspectTable prospects={items} filters={filters} onSort={onFilter} />
							<ProspectCards prospects={items} />
						</Panel>
						<Paging
							page={filters.page}
							rows={items.length}
							hasMore={hasMore}
							total={prospectsTotal(filters)}
							onPage={(page) => onFilter({ page })}
						/>
					</>
				)}
			</DataState>
		</Page>
	);
}
