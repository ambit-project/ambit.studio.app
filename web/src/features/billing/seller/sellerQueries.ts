import { queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import { billingSellerChange, billingSellersList } from "#/api/generated/billing/endpoints";
import type { BillingSellerChangeRequest } from "#/api/generated/billing/models";
import { BILLING } from "#/api/queryKeys";
import { useRefreshBilling } from "#/features/billing/charges/chargeQueries";

/** Our own company, or null before somebody enters it. */
export const sellerQuery = queryOptions({
	queryKey: [...BILLING, "seller"],
	queryFn: async ({ signal }) => (await billingSellersList({}, { signal })).items[0] ?? null,
});

export function useReadSeller() {
	const queryClient = useQueryClient();
	return () => queryClient.query({ ...sellerQuery, staleTime: 0 });
}

export function useChangeSeller() {
	return useMutation({
		mutationFn: (data: BillingSellerChangeRequest) => billingSellerChange(data),
		onSuccess: useRefreshBilling(),
	});
}
