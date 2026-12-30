import { keepPreviousData, queryOptions, useMutation } from "@tanstack/react-query";
import {
	billingClientsList,
	billingPaymentAdd,
	billingPaymentPreview,
	billingPaymentsCount,
	billingPaymentsList,
	billingPaymentWithdraw,
} from "#/api/generated/billing/endpoints";
import type {
	BillingPaymentAddRequest,
	BillingPaymentPreviewParams,
	BillingPaymentWithdrawRequest,
} from "#/api/generated/billing/models";
import { BILLING } from "#/api/queryKeys";
import { PAGE_SIZE } from "#/components/lists/Paging";
import type { TotalQuery } from "#/components/lists/useTotal";
import { orderOf, type PaymentFilters } from "#/features/billing/payments/paymentFilters";
import { useRefreshBilling } from "#/features/billing/useRefreshBilling";

const toParams = ({ search, status }: PaymentFilters) => ({ q: search, status });

export function paymentsQuery(filters: PaymentFilters) {
	const params = { ...toParams(filters), ...orderOf(filters), page: filters.page };
	return queryOptions({
		queryKey: [...BILLING, "payments", params],
		queryFn: ({ signal }) => billingPaymentsList({ ...params, pageSize: PAGE_SIZE }, { signal }),
		placeholderData: keepPreviousData,
	});
}

export const paymentsTotal = (filters: PaymentFilters): TotalQuery => ({
	queryKey: [...BILLING, "payments-count", toParams(filters)],
	queryFn: async () => (await billingPaymentsCount(toParams(filters))).items[0]?.total ?? 0,
});

export const payerChoiceQuery = (text: string) => ({
	queryKey: [...BILLING, "client-choice", text],
	queryFn: async () =>
		(await billingClientsList({ q: text || undefined, sort: "name", pageSize: 20 })).items,
});

export const previewQuery = (params: BillingPaymentPreviewParams) =>
	queryOptions({
		queryKey: [...BILLING, "payment-preview", params],
		queryFn: async ({ signal }) => (await billingPaymentPreview(params, { signal })).items,
	});

export function useAddPayment() {
	return useMutation({
		mutationFn: (data: BillingPaymentAddRequest) => billingPaymentAdd(data),
		onSuccess: useRefreshBilling(),
	});
}

export function useWithdrawPayment() {
	return useMutation({
		mutationFn: (data: BillingPaymentWithdrawRequest) => billingPaymentWithdraw(data),
		onSuccess: useRefreshBilling(),
	});
}
