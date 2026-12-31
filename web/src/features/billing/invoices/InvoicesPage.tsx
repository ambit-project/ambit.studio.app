import { useQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { EmptyList } from "#/components/lists/EmptyList";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { Paging } from "#/components/lists/Paging";
import { SearchField } from "#/components/lists/SearchField";
import { useCan } from "#/features/auth/authQueries";
import { InvoiceCards, InvoiceTable } from "#/features/billing/invoices/InvoiceList";
import type { InvoiceFilters } from "#/features/billing/invoices/invoiceFilters";
import { invoicesQuery, invoicesTotal } from "#/features/billing/invoices/invoiceQueries";
import { KINDS, STATUSES } from "#/features/billing/invoices/statuses";
import { SellerDialog } from "#/features/billing/seller/SellerDialog";

type Props = {
	filters: InvoiceFilters;
	/** Changes only what it gets, and goes back to the first page unless it gets a page. */
	onFilter: (change: InvoiceFilters) => void;
};

const STATUS_OPTIONS = Object.entries(STATUSES).map(([value, { name }]) => ({ value, name }));
const KIND_OPTIONS = Object.entries(KINDS).map(([value, name]) => ({ value, name }));

export function InvoicesPage({ filters, onFilter }: Props) {
	const invoices = useQuery(invoicesQuery(filters));
	const canManage = useCan("billing.manage");
	return (
		<Page
			title="Invoices"
			description="Drafts, issued invoices and their corrections."
			actions={canManage && <SellerDialog />}
		>
			<search className="flex flex-wrap items-center gap-x-4 gap-y-3">
				<SearchField
					label="Number or client"
					maxLength={100}
					value={filters.search}
					onSearch={(search) => onFilter({ search })}
				/>
				<FilterSelect
					label="Status"
					value={filters.status}
					options={STATUS_OPTIONS}
					onChange={(status) => onFilter({ status: status as InvoiceFilters["status"] })}
				/>
				<FilterSelect
					label="Kind"
					value={filters.kind}
					options={KIND_OPTIONS}
					onChange={(kind) => onFilter({ kind: kind as InvoiceFilters["kind"] })}
				/>
			</search>
			<DataState
				query={invoices}
				isEmpty={({ items }) => items.length === 0}
				empty={
					<EmptyList
						page={filters.page}
						filtered={Boolean(filters.search || filters.status || filters.kind)}
						noMatch="No invoices match these filters."
						nothing="There are no invoices yet. Prepare the first ones on the page To invoice."
						onFirstPage={() => onFilter({ page: undefined })}
						onClear={() => onFilter({ search: undefined, status: undefined, kind: undefined })}
					/>
				}
			>
				{({ items, hasMore }) => (
					<>
						<Panel busy={invoices.isPlaceholderData}>
							<InvoiceTable invoices={items} filters={filters} onSort={onFilter} />
							<InvoiceCards invoices={items} />
						</Panel>
						<Paging
							page={filters.page}
							rows={items.length}
							hasMore={hasMore}
							total={invoicesTotal(filters)}
							onPage={(page) => onFilter({ page })}
						/>
					</>
				)}
			</DataState>
		</Page>
	);
}
