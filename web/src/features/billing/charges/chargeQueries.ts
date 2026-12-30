import { queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import { allPages } from "#/api/allPages";
import {
	billingChargeRestore,
	billingChargeSkip,
	billingChargesList,
	billingDraftsPrepare,
} from "#/api/generated/billing/endpoints";
import type { BillingDraftsPrepareRequest } from "#/api/generated/billing/models";
import { BILLING } from "#/api/queryKeys";

export type ChargeView = "waiting" | "skipped";

/** All of them, because a client with a part of the charges would get a part of an invoice. */
export const chargesQuery = (status: ChargeView) =>
	queryOptions({
		queryKey: [...BILLING, "charges", status],
		queryFn: ({ signal }) =>
			allPages((after) =>
				billingChargesList({ status, sort: "clientName", pageSize: 200, after }, { signal }),
			),
	});

/** What is on an invoice does not wait, and the other way round, so all of it is read again. */
export function useRefreshBilling() {
	const queryClient = useQueryClient();
	return () => queryClient.invalidateQueries({ queryKey: BILLING });
}

export function usePrepareDrafts() {
	return useMutation({
		mutationFn: (data: BillingDraftsPrepareRequest) => billingDraftsPrepare(data),
		onSettled: useRefreshBilling(),
	});
}

export function useSkipCharge() {
	return useMutation({
		mutationFn: (data: { id: string; reason: string }) => billingChargeSkip(data),
		onSuccess: useRefreshBilling(),
	});
}

export function useRestoreCharge() {
	return useMutation({
		mutationFn: ({ id }: { id: string; name: string }) => billingChargeRestore({ id }),
		onSettled: useRefreshBilling(),
	});
}
