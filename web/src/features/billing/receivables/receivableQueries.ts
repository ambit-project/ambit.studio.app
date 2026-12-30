import { keepPreviousData, queryOptions } from "@tanstack/react-query";
import { billingReceivables } from "#/api/generated/billing/endpoints";
import { BILLING } from "#/api/queryKeys";

/** On a day, or today. The most overdue are first. */
export const receivablesQuery = (asOf?: string) =>
	queryOptions({
		queryKey: [...BILLING, "receivables", asOf],
		queryFn: async ({ signal }) => (await billingReceivables({ asOf }, { signal })).items,
		placeholderData: keepPreviousData,
	});
