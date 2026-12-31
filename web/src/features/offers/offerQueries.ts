import { keepPreviousData, queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	crmCompaniesGet,
	crmContactsList,
	crmOfferApprove,
	crmOfferChange,
	crmOfferChangesList,
	crmOfferCreate,
	crmOfferDelete,
	crmOfferLineAdd,
	crmOfferLineChange,
	crmOfferLineRemove,
	crmOfferLinesList,
	crmOfferLose,
	crmOfferMarkSent,
	crmOfferReopen,
	crmOfferSend,
	crmOffersCount,
	crmOffersGet,
	crmOffersList,
	crmOfferWin,
} from "#/api/generated/crm/endpoints";
import type {
	CrmOfferChangeRequest,
	CrmOfferCreateRequest,
	CrmOfferLineAddRequest,
	CrmOfferLineChangeRequest,
	CrmOfferSendRequest,
	CrmOffersRow,
} from "#/api/generated/crm/models";
import { newId } from "#/api/newId";
import { ACTIVITIES, COMPANIES, CONTACTS, LEADS } from "#/api/queryKeys";
import { historyOptions } from "#/components/history/historyOptions";
import { PAGE_SIZE } from "#/components/lists/Paging";
import type { TotalQuery } from "#/components/lists/useTotal";
import { type OfferFilters, orderOf } from "#/features/offers/offerFilters";
import type { Step } from "#/features/offers/statuses";

/** Below the leads, because a change of a lead also changes what can be done with its offers. */
const OFFERS = [...LEADS, "offers"] as const;

const toParams = ({ search, status }: OfferFilters) => ({ q: search, status });

export function offersQuery(filters: OfferFilters) {
	const params = { ...toParams(filters), ...orderOf(filters), page: filters.page };
	return queryOptions({
		queryKey: [...OFFERS, "list", params],
		queryFn: ({ signal }) => crmOffersList({ ...params, pageSize: PAGE_SIZE }, { signal }),
		placeholderData: keepPreviousData,
	});
}

export const offersTotal = (filters: OfferFilters): TotalQuery => ({
	queryKey: [...OFFERS, "count", toParams(filters)],
	queryFn: async () => (await crmOffersCount(toParams(filters))).items[0]?.total ?? 0,
});

/** The newest first. */
export const leadOffersQuery = (leadId: string) =>
	queryOptions({
		queryKey: [...OFFERS, "lead", leadId],
		queryFn: ({ signal }) =>
			crmOffersList({ leadId, sort: "createdAt", desc: true, pageSize: 200 }, { signal }),
	});

export const offerQuery = (id: string) =>
	queryOptions({
		queryKey: [...OFFERS, "one", id],
		queryFn: ({ signal }) => crmOffersGet(id, { signal }),
		// Until the PDF is ready, or the mail has gone. It takes a few seconds, or much longer when the worker has to try again.
		refetchInterval: ({ state }) =>
			(state.data?.pdfStatus === "preparing" || state.data?.status === "sending") &&
			(state.dataUpdateCount < 60 ? 1000 : 10_000),
	});

export const linesQuery = (offerId: string) =>
	queryOptions({
		queryKey: [...OFFERS, "lines", offerId],
		queryFn: async ({ signal }) =>
			(await crmOfferLinesList({ offerId, sort: "position", pageSize: 200 }, { signal })).items,
	});

/** Addresses in the company, first those of people. Asked again each time, because somebody may have just added one. */
export const recipientsQuery = (companyId: string) =>
	queryOptions({
		queryKey: [...CONTACTS, companyId, "recipients"],
		queryFn: async ({ signal }) => {
			const [people, company] = await Promise.all([
				crmContactsList({ companyId, sort: "name", pageSize: 200 }, { signal }),
				crmCompaniesGet(companyId, { signal }),
			]);
			return [...people.items, company].flatMap(({ name, email }) =>
				email ? [{ name, email }] : [],
			);
		},
		gcTime: 0,
	});

export const offerChangesQuery = (offerId: string) =>
	historyOptions([...OFFERS, offerId], (paging, signal) =>
		crmOfferChangesList({ offerId, ...paging }, { signal }),
	);

/** The newest version, also when an older one is in memory. */
export function useReadOffer() {
	const queryClient = useQueryClient();
	return (id: string) => queryClient.query({ ...offerQuery(id), staleTime: 0 });
}

function useRefresh() {
	const queryClient = useQueryClient();
	return () =>
		Promise.all([
			queryClient.invalidateQueries({ queryKey: LEADS }),
			// A won offer closes its lead and makes a client.
			queryClient.invalidateQueries({ queryKey: ACTIVITIES }),
			queryClient.invalidateQueries({ queryKey: COMPANIES }),
		]);
}

export function useCreateOffer() {
	return useMutation({
		mutationFn: async (data: CrmOfferCreateRequest) => newId(await crmOfferCreate(data)),
		onSuccess: useRefresh(),
	});
}

export function useChangeOffer() {
	return useMutation({
		mutationFn: (data: CrmOfferChangeRequest) => crmOfferChange(data),
		onSuccess: useRefresh(),
	});
}

export function useAddLine() {
	return useMutation({
		mutationFn: (data: CrmOfferLineAddRequest) => crmOfferLineAdd(data),
		onSuccess: useRefresh(),
	});
}

export function useChangeLine() {
	return useMutation({
		mutationFn: (data: CrmOfferLineChangeRequest) => crmOfferLineChange(data),
		onSuccess: useRefresh(),
	});
}

/** Refreshes also after a refusal: it often means that the page is out of date. */
export function useRemoveLine() {
	return useMutation({
		mutationFn: (data: { id: string; rowVersion: number | null }) => crmOfferLineRemove(data),
		onSettled: useRefresh(),
	});
}

export type OfferMail = Pick<CrmOfferSendRequest, "recipient" | "subject" | "body">;

type StepRequest = { offer: CrmOffersRow; step: Step; reason?: string; mail?: OfferMail };

const NO_MAIL: OfferMail = { recipient: null, subject: null, body: null };

/** Leaves the page of a deleted offer first, because it cannot be read again. */
export function useTakeStep(leave: () => Promise<void>) {
	return useMutation({
		mutationFn: async ({
			offer: { id, rowVersion },
			step,
			reason = "",
			mail = NO_MAIL,
		}: StepRequest) => {
			const key = { id, rowVersion };
			switch (step) {
				case "approve":
					return crmOfferApprove(key);
				case "reopen":
					return crmOfferReopen(key);
				case "send":
					return crmOfferSend({ ...key, ...mail });
				case "mark-sent":
					return crmOfferMarkSent(key);
				case "win":
					return crmOfferWin(key);
				case "lose":
					return crmOfferLose({ ...key, reason });
				case "delete":
					await crmOfferDelete(key);
					return leave();
			}
		},
		onSettled: useRefresh(),
	});
}
