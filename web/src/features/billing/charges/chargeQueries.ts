import { queryOptions, useMutation } from "@tanstack/react-query";
import { allPages } from "#/api/allPages";
import {
	billingChargeRestore,
	billingChargeSkip,
	billingChargesList,
	billingDraftsPrepare,
} from "#/api/generated/billing/endpoints";
import type { BillingDraftsPrepareRequest } from "#/api/generated/billing/models";
import { BILLING } from "#/api/queryKeys";
import { useRefreshBilling } from "#/features/billing/useRefreshBilling";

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
