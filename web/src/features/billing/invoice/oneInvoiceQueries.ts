import { queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	billingDraftDelete,
	billingDraftLineAdd,
	billingDraftLineChange,
	billingDraftLineRemove,
	billingInvoiceCorrect,
	billingInvoiceIssue,
	billingInvoiceLinesList,
	billingInvoicePartiesGet,
	billingInvoicesGet,
	billingInvoicesList,
	billingInvoiceVatList,
	billingVatRatesList,
} from "#/api/generated/billing/endpoints";
import type {
	BillingDraftLineAddRequest,
	BillingDraftLineChangeRequest,
	BillingInvoiceIssueRequest,
	BillingInvoicesRow,
} from "#/api/generated/billing/models";
import { newId } from "#/api/newId";
import { BILLING } from "#/api/queryKeys";
import { useRefreshBilling } from "#/features/billing/charges/chargeQueries";

export const invoiceQuery = (id: string) =>
	queryOptions({
		queryKey: [...BILLING, "invoice", id],
		queryFn: ({ signal }) => billingInvoicesGet(id, { signal }),
	});

/** Everything that is printed, in one piece, so the page never shows new lines with old sums. */
export const documentQuery = (id: string) =>
	queryOptions({
		queryKey: [...BILLING, "document", id],
		queryFn: async ({ signal }) => {
			const [parties, lines, vat] = await Promise.all([
				billingInvoicePartiesGet(id, { signal }),
				billingInvoiceLinesList({ invoiceId: id, sort: "position", pageSize: 200 }, { signal }),
				billingInvoiceVatList({ invoiceId: id, sort: "position", pageSize: 200 }, { signal }),
			]);
			return { parties, lines: lines.items, vat: vat.items };
		},
	});

export type InvoiceContent = Awaited<
	ReturnType<NonNullable<ReturnType<typeof documentQuery>["queryFn"]>>
>;

export const correctionsQuery = (id: string) =>
	queryOptions({
		queryKey: [...BILLING, "corrections", id],
		queryFn: async ({ signal }) =>
			(
				await billingInvoicesList(
					{ correctedInvoiceId: id, sort: "createdAt", pageSize: 200 },
					{ signal },
				)
			).items,
	});

/** They never change. */
export const vatRatesQuery = queryOptions({
	queryKey: ["vat-rates"],
	queryFn: async ({ signal }) =>
		(await billingVatRatesList({ sort: "position", pageSize: 200 }, { signal })).items,
	staleTime: Number.POSITIVE_INFINITY,
});

/** The newest version, also when an older one is in memory. */
export function useReadInvoice() {
	const queryClient = useQueryClient();
	return (id: string) => queryClient.query({ ...invoiceQuery(id), staleTime: 0 });
}

export function useAddLine() {
	return useMutation({
		mutationFn: (data: BillingDraftLineAddRequest) => billingDraftLineAdd(data),
		onSuccess: useRefreshBilling(),
	});
}

export function useChangeLine() {
	return useMutation({
		mutationFn: (data: BillingDraftLineChangeRequest) => billingDraftLineChange(data),
		onSuccess: useRefreshBilling(),
	});
}

/** Refreshes also after a refusal: it often means that the page is out of date. */
export function useRemoveLine() {
	return useMutation({
		mutationFn: (data: { id: string; rowVersion: number | null; name: string }) =>
			billingDraftLineRemove({ id: data.id, rowVersion: data.rowVersion }),
		onSettled: useRefreshBilling(),
	});
}

export function useIssue() {
	return useMutation({
		mutationFn: (data: BillingInvoiceIssueRequest) => billingInvoiceIssue(data),
		onSuccess: useRefreshBilling(),
	});
}

export function useCorrect() {
	return useMutation({
		mutationFn: async (data: { invoiceId: string; reason: string }) =>
			newId(await billingInvoiceCorrect(data)),
		onSuccess: useRefreshBilling(),
	});
}

/** Leaves the page first, because a deleted draft cannot be read again. */
export function useDeleteDraft(leave: () => Promise<void>) {
	const refresh = useRefreshBilling();
	return useMutation({
		mutationFn: ({ id, rowVersion }: BillingInvoicesRow) => billingDraftDelete({ id, rowVersion }),
		onSuccess: leave,
		onSettled: refresh,
	});
}
