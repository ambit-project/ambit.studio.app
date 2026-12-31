import { keepPreviousData, queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	marketingRequestAccept,
	marketingRequestCancel,
	marketingRequestChangesList,
	marketingRequestCreate,
	marketingRequestReturn,
	marketingRequestStatusHistoryList,
	marketingRequestSubmit,
	marketingRequestsCount,
	marketingRequestsGet,
	marketingRequestsList,
	marketingRequestTake,
	marketingRequestUpdate,
} from "#/api/generated/marketing/endpoints";
import type {
	MarketingRequestCreateRequest,
	MarketingRequestReturnRequest,
	MarketingRequestSubmitRequest,
	MarketingRequestsRow,
	MarketingRequestUpdateRequest,
} from "#/api/generated/marketing/models";
import { newId } from "#/api/newId";
import { MARKETING } from "#/api/queryKeys";
import { historyOptions } from "#/components/history/historyOptions";
import { PAGE_SIZE } from "#/components/lists/Paging";
import type { TotalQuery } from "#/components/lists/useTotal";
import { orderOf, type RequestFilters, toParams } from "#/features/marketing/requestFilters";

export function requestsQuery(filters: RequestFilters, myId: string) {
	const params = { ...toParams(filters, myId), ...orderOf(filters), page: filters.page };
	return queryOptions({
		queryKey: [...MARKETING, "list", params],
		queryFn: ({ signal }) => marketingRequestsList({ ...params, pageSize: PAGE_SIZE }, { signal }),
		placeholderData: keepPreviousData,
	});
}

export function requestsTotal(filters: RequestFilters, myId: string): TotalQuery {
	const params = toParams(filters, myId);
	return {
		queryKey: [...MARKETING, "count", params],
		queryFn: async () => (await marketingRequestsCount(params)).items[0]?.total ?? 0,
	};
}

export const requestQuery = (id: string) =>
	queryOptions({
		queryKey: [...MARKETING, "one", id],
		queryFn: ({ signal }) => marketingRequestsGet(id, { signal }),
	});

export const statusHistoryQuery = (requestId: string) =>
	queryOptions({
		queryKey: [...MARKETING, "statuses", requestId],
		queryFn: ({ signal }) =>
			marketingRequestStatusHistoryList(
				{ requestId, sort: "id", desc: true, pageSize: 200 },
				{ signal },
			),
	});

/** The newest first. */
export const requestChangesQuery = (requestId: string) =>
	historyOptions([...MARKETING, requestId], (paging, signal) =>
		marketingRequestChangesList({ requestId, ...paging }, { signal }),
	);

/** The newest version, also when an older one is in memory. */
export function useReadRequest() {
	const queryClient = useQueryClient();
	return (id: string) => queryClient.query({ ...requestQuery(id), staleTime: 0 });
}

function useRefresh() {
	const queryClient = useQueryClient();
	return () => queryClient.invalidateQueries({ queryKey: MARKETING });
}

export function useCreateRequest() {
	return useMutation({
		mutationFn: async (data: MarketingRequestCreateRequest) =>
			newId(await marketingRequestCreate(data)),
		onSuccess: useRefresh(),
	});
}

export function useChangeRequest() {
	return useMutation({
		mutationFn: (data: MarketingRequestUpdateRequest) => marketingRequestUpdate(data),
		onSuccess: useRefresh(),
	});
}

export function useSubmitRequest() {
	return useMutation({
		mutationFn: (data: MarketingRequestSubmitRequest) => marketingRequestSubmit(data),
		onSuccess: useRefresh(),
	});
}

export function useReturnRequest() {
	return useMutation({
		mutationFn: (data: MarketingRequestReturnRequest) => marketingRequestReturn(data),
		onSuccess: useRefresh(),
	});
}

const SIMPLE = {
	take: marketingRequestTake,
	accept: marketingRequestAccept,
	cancel: marketingRequestCancel,
};

export type SimpleStep = keyof typeof SIMPLE;

/** Steps that need no text. Refreshes also after a refusal: it often means that the page is out of date. */
export function useTakeStep() {
	return useMutation({
		mutationFn: ({
			request: { id, rowVersion },
			step,
		}: {
			request: MarketingRequestsRow;
			step: SimpleStep;
		}) => SIMPLE[step]({ id, rowVersion }),
		onSettled: useRefresh(),
	});
}
