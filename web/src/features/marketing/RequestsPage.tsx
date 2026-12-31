import { useQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { EmptyList } from "#/components/lists/EmptyList";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { Paging } from "#/components/lists/Paging";
import { SearchField } from "#/components/lists/SearchField";
import { NewRequestDialog } from "#/features/marketing/forms/RequestDialogs";
import { RequestCards, RequestTable } from "#/features/marketing/list/RequestList";
import { isFiltered, type RequestFilters } from "#/features/marketing/requestFilters";
import { requestsQuery, requestsTotal } from "#/features/marketing/requestQueries";
import { KIND_OPTIONS, STATUSES } from "#/features/marketing/requests";
import { useViewer } from "#/features/marketing/useViewer";

type Props = {
	filters: RequestFilters;
	/** Changes only what it gets, and goes back to the first page unless it gets a page. */
	onFilter: (change: RequestFilters) => void;
};

const NO_FILTERS = { search: undefined, status: undefined, kind: undefined, mine: undefined };

const STATUS_OPTIONS = Object.entries(STATUSES).map(([value, { name }]) => ({ value, name }));

export function RequestsPage({ filters, onFilter }: Props) {
	const { id, orders, works } = useViewer();
	const requests = useQuery(requestsQuery(filters, id));
	const mine = [
		...(orders ? [{ value: "ordered", name: "Ordered by me" }] : []),
		...(works ? [{ value: "taken", name: "Assigned to me" }] : []),
	];
	return (
		<Page
			title="Requests"
			description="Campaigns and posts that sales orders from marketing."
			actions={orders && <NewRequestDialog />}
		>
			<search className="flex flex-wrap items-center gap-x-4 gap-y-3">
				<SearchField
					label="Title"
					maxLength={100}
					value={filters.search}
					onSearch={(search) => onFilter({ search })}
				/>
				<FilterSelect
					label="Status"
					value={filters.status}
					options={STATUS_OPTIONS}
					onChange={(status) => onFilter({ status: status as RequestFilters["status"] })}
				/>
				<FilterSelect
					label="Kind"
					value={filters.kind}
					options={KIND_OPTIONS}
					onChange={(kind) => onFilter({ kind: kind as RequestFilters["kind"] })}
				/>
				<FilterSelect
					label="Mine"
					value={filters.mine}
					options={mine}
					onChange={(mine) => onFilter({ mine: mine as RequestFilters["mine"] })}
				/>
			</search>
			<DataState
				query={requests}
				isEmpty={({ items }) => items.length === 0}
				empty={
					<EmptyList
						page={filters.page}
						filtered={isFiltered(filters)}
						noMatch="No requests match these filters."
						nothing="There are no requests yet."
						onFirstPage={() => onFilter({ page: undefined })}
						onClear={() => onFilter(NO_FILTERS)}
					/>
				}
			>
				{({ items, hasMore }) => (
					<>
						<Panel busy={requests.isPlaceholderData}>
							<RequestTable requests={items} filters={filters} onSort={onFilter} />
							<RequestCards requests={items} />
						</Panel>
						<Paging
							page={filters.page}
							rows={items.length}
							hasMore={hasMore}
							total={requestsTotal(filters, id)}
							onPage={(page) => onFilter({ page })}
						/>
					</>
				)}
			</DataState>
		</Page>
	);
}
