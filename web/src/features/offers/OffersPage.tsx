import { useQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { EmptyList } from "#/components/lists/EmptyList";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { Paging } from "#/components/lists/Paging";
import { SearchField } from "#/components/lists/SearchField";
import { OfferCards, OfferTable } from "#/features/offers/OfferList";
import type { OfferFilters } from "#/features/offers/offerFilters";
import { offersQuery, offersTotal } from "#/features/offers/offerQueries";
import { STATUSES } from "#/features/offers/statuses";

type Props = {
	filters: OfferFilters;
	/** Changes only what it gets, and goes back to the first page unless it gets a page. */
	onFilter: (change: OfferFilters) => void;
};

const STATUS_OPTIONS = Object.entries(STATUSES).map(([value, { name }]) => ({ value, name }));

export function OffersPage({ filters, onFilter }: Props) {
	const offers = useQuery(offersQuery(filters));
	return (
		<Page title="Offers" description="Prices given to clients, and what they said.">
			<search className="flex flex-wrap items-center gap-x-4 gap-y-3">
				<SearchField
					label="Number or company"
					maxLength={100}
					value={filters.search}
					onSearch={(search) => onFilter({ search })}
				/>
				<FilterSelect
					label="Status"
					value={filters.status}
					options={STATUS_OPTIONS}
					onChange={(status) => onFilter({ status: status as OfferFilters["status"] })}
				/>
			</search>
			<DataState
				query={offers}
				isEmpty={({ items }) => items.length === 0}
				empty={
					<EmptyList
						page={filters.page}
						filtered={Boolean(filters.search || filters.status)}
						noMatch="No offers match these filters."
						nothing="There are no offers yet. Prepare the first one on the page of a lead."
						onFirstPage={() => onFilter({ page: undefined })}
						onClear={() => onFilter({ search: undefined, status: undefined })}
					/>
				}
			>
				{({ items, hasMore }) => (
					<>
						<Panel busy={offers.isPlaceholderData}>
							<OfferTable offers={items} filters={filters} onSort={onFilter} />
							<OfferCards offers={items} />
						</Panel>
						<Paging
							page={filters.page}
							rows={items.length}
							hasMore={hasMore}
							total={offersTotal(filters)}
							onPage={(page) => onFilter({ page })}
						/>
					</>
				)}
			</DataState>
		</Page>
	);
}
