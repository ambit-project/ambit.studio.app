import { keepPreviousData, queryOptions, useMutation } from "@tanstack/react-query";
import {
	billingClientPaymentDaysSet,
	billingClientStatement,
	billingClientsGet,
} from "#/api/generated/billing/endpoints";
import type { BillingClientPaymentDaysSetRequest } from "#/api/generated/billing/models";
import { BILLING } from "#/api/queryKeys";
import type { Currency } from "#/features/billing/currencies";
import { useRefreshBilling } from "#/features/billing/useRefreshBilling";

export const clientQuery = (id: string) =>
	queryOptions({
		queryKey: [...BILLING, "client", id],
		queryFn: ({ signal }) => billingClientsGet(id, { signal }),
	});

export const statementQuery = (clientId: string, currencyCode: Currency) =>
	queryOptions({
		queryKey: [...BILLING, "statement", clientId, currencyCode],
		queryFn: async ({ signal }) =>
			(await billingClientStatement({ clientId, currencyCode }, { signal })).items,
		placeholderData: keepPreviousData,
	});

export function useSetPaymentDays() {
	return useMutation({
		mutationFn: (data: BillingClientPaymentDaysSetRequest) => billingClientPaymentDaysSet(data),
		onSuccess: useRefreshBilling(),
	});
}
