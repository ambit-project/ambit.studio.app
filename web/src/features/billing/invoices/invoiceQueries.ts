import { keepPreviousData, queryOptions } from "@tanstack/react-query";
import { billingInvoicesCount, billingInvoicesList } from "#/api/generated/billing/endpoints";
import { BILLING } from "#/api/queryKeys";
import { PAGE_SIZE } from "#/components/lists/Paging";
import type { TotalQuery } from "#/components/lists/useTotal";
import { type InvoiceFilters, orderOf } from "#/features/billing/invoices/invoiceFilters";

const toParams = ({ search, status, kind }: InvoiceFilters) => ({ q: search, status, kind });

export function invoicesQuery(filters: InvoiceFilters) {
	const params = { ...toParams(filters), ...orderOf(filters), page: filters.page };
	return queryOptions({
		queryKey: [...BILLING, "invoices", params],
		queryFn: ({ signal }) => billingInvoicesList({ ...params, pageSize: PAGE_SIZE }, { signal }),
		placeholderData: keepPreviousData,
	});
}

export const invoicesTotal = (filters: InvoiceFilters): TotalQuery => ({
	queryKey: [...BILLING, "count", toParams(filters)],
	queryFn: async () => (await billingInvoicesCount(toParams(filters))).items[0]?.total ?? 0,
});
