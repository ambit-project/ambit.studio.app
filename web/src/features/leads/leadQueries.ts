import {
	infiniteQueryOptions,
	keepPreviousData,
	queryOptions,
	useMutation,
	useQueryClient,
} from "@tanstack/react-query";
import {
	crmCompaniesSearch,
	crmLeadAssign,
	crmLeadChangeStage,
	crmLeadChangesList,
	crmLeadCreate,
	crmLeadLose,
	crmLeadReopen,
	crmLeadStageHistoryList,
	crmLeadsCount,
	crmLeadsGet,
	crmLeadsList,
	crmLeadsWithoutNextStepList,
	crmLeadUpdate,
	crmLeadWin,
} from "#/api/generated/crm/endpoints";
import type {
	CrmLeadAssignRequest,
	CrmLeadCreateRequest,
	CrmLeadsRow,
	CrmLeadUpdateRequest,
} from "#/api/generated/crm/models";
import { newId } from "#/api/newId";
import { ACTIVITIES, COMPANIES, LEADS } from "#/api/queryKeys";
import { monthRange } from "#/components/data/months";
import { historyOptions } from "#/components/history/historyOptions";
import { PAGE_SIZE } from "#/components/lists/Paging";
import type { TotalQuery } from "#/components/lists/useTotal";
import { useCan, useMe } from "#/features/auth/authQueries";
import { type LeadFilters, orderOf } from "#/features/leads/leadFilters";
import { OPEN_STAGES, type Stage } from "#/features/leads/stages";

function toParams({ search, owner, stage, closed, currency }: LeadFilters) {
	const range = closed ? monthRange(closed) : undefined;
	return {
		q: search,
		ownerId: owner,
		stage,
		currencyCode: currency,
		closedAtFrom: range?.from,
		closedAtTo: range?.to,
	};
}

/**
 * Whose leads to ask for. Without the permission it is always the signed-in person. The database shows no others anyway, but only
 * from this it knows how few there are, and does not go through the leads of everybody.
 */
export function useLeadOwner(chosen?: string) {
	const { id } = useMe();
	return useCan("leads.all") ? chosen : id;
}

export function leadsQuery(filters: LeadFilters) {
	const params = { ...toParams(filters), ...orderOf(filters), page: filters.page };
	return queryOptions({
		queryKey: [...LEADS, "list", params],
		queryFn: ({ signal }) => crmLeadsList({ ...params, pageSize: PAGE_SIZE }, { signal }),
		placeholderData: keepPreviousData,
	});
}

export const leadsTotal = (filters: LeadFilters): TotalQuery => ({
	queryKey: [...LEADS, "count", toParams(filters)],
	queryFn: async () => (await crmLeadsCount(toParams(filters))).items[0]?.total ?? 0,
});

/** One column of the board. What has to be done first is at the top, and what nobody plans to do at the bottom. */
export function columnQuery({ search, owner }: LeadFilters, stage: Stage) {
	const params = { q: search, ownerId: owner, stage };
	return queryOptions({
		queryKey: [...LEADS, "column", params],
		queryFn: ({ signal }) =>
			crmLeadsList({ ...params, sort: "nextStepAt", pageSize: PAGE_SIZE }, { signal }),
		placeholderData: keepPreviousData,
	});
}

/** Open leads of the desk. What has to be done first is at the top. */
export const openLeadsQuery = (params: { companyId?: string; ownerId?: string }) =>
	infiniteQueryOptions({
		queryKey: [...LEADS, "desk", params],
		queryFn: ({ pageParam, signal }) =>
			crmLeadsList(
				{
					...params,
					stageIn: OPEN_STAGES.join(","),
					sort: "nextStepAt",
					pageSize: PAGE_SIZE,
					page: pageParam,
				},
				{ signal },
			),
		initialPageParam: 1,
		getNextPageParam: ({ hasMore }, _, page) => (hasMore ? page + 1 : undefined),
		placeholderData: keepPreviousData,
	});

export const companyLeadsQuery = (companyId: string) =>
	queryOptions({
		queryKey: [...LEADS, "company", companyId],
		queryFn: ({ signal }) =>
			crmLeadsList({ companyId, sort: "createdAt", desc: true, pageSize: 200 }, { signal }),
	});

export const leadQuery = (id: string) =>
	queryOptions({
		queryKey: [...LEADS, "one", id],
		queryFn: ({ signal }) => crmLeadsGet(id, { signal }),
	});

export const stageHistoryQuery = (leadId: string) =>
	queryOptions({
		queryKey: [...LEADS, "stages", leadId],
		queryFn: ({ signal }) =>
			crmLeadStageHistoryList({ leadId, sort: "id", desc: true, pageSize: 200 }, { signal }),
	});

/** The newest first. */
export const leadChangesQuery = (leadId: string) =>
	historyOptions([...LEADS, leadId], (paging, signal) =>
		crmLeadChangesList({ leadId, ...paging }, { signal }),
	);

/** Open leads that nobody plans to do anything about. Those that wait the longest are first. */
export const waitingLeadsQuery = (ownerId: string | undefined) =>
	infiniteQueryOptions({
		queryKey: [...LEADS, "waiting", ownerId],
		queryFn: ({ pageParam, signal }) =>
			crmLeadsWithoutNextStepList(
				{ ownerId, sort: "createdAt", pageSize: 8, page: pageParam },
				{ signal },
			),
		initialPageParam: 1,
		getNextPageParam: ({ hasMore }, _, page) => (hasMore ? page + 1 : undefined),
	});

export type FoundCompany = { id: string; name: string; taxId: string | null };

export const companyChoiceQuery = (text: string) => ({
	queryKey: [...COMPANIES, "search", text],
	queryFn: async () => (await crmCompaniesSearch({ text })).items as FoundCompany[],
});

/** The newest version, also when an older one is in memory. */
export function useReadLead() {
	const queryClient = useQueryClient();
	return (id: string) => queryClient.query({ ...leadQuery(id), staleTime: 0 });
}

/** Also after a refusal: it often means that the page is out of date. */
function useRefresh() {
	const queryClient = useQueryClient();
	return () =>
		Promise.all([
			queryClient.invalidateQueries({ queryKey: LEADS }),
			// Who sees a lead also sees what is planned about it.
			queryClient.invalidateQueries({ queryKey: ACTIVITIES }),
			// A won lead makes a client.
			queryClient.invalidateQueries({ queryKey: COMPANIES }),
		]);
}

export function useCreateLead() {
	return useMutation({
		mutationFn: async (data: CrmLeadCreateRequest) => newId(await crmLeadCreate(data)),
		onSuccess: useRefresh(),
	});
}

export function useChangeLead() {
	return useMutation({
		mutationFn: (data: CrmLeadUpdateRequest) => crmLeadUpdate(data),
		onSuccess: useRefresh(),
	});
}

export function useAssignLead() {
	return useMutation({
		mutationFn: (data: CrmLeadAssignRequest) => crmLeadAssign(data),
		onSettled: useRefresh(),
	});
}

/** A stage, or back from a closed one to where the lead was before. */
export type Step = Stage | "reopen";

type StepRequest = { lead: CrmLeadsRow; step: Step; reason?: string };

export function useTakeStep() {
	return useMutation({
		mutationFn: ({ lead: { id, rowVersion }, step, reason = "" }: StepRequest) => {
			switch (step) {
				case "won":
					return crmLeadWin({ id, rowVersion });
				case "lost":
					return crmLeadLose({ id, rowVersion, reason });
				case "reopen":
					return crmLeadReopen({ id, rowVersion });
				default:
					return crmLeadChangeStage({ id, rowVersion, stage: step });
			}
		},
		onSettled: useRefresh(),
	});
}

/** How many open leads each stage has. */
export const pipelineQuery = queryOptions({
	queryKey: [...LEADS, "count", "pipeline"],
	queryFn: async ({ signal }) =>
		Promise.all(
			OPEN_STAGES.map(async (stage) => ({
				stage,
				count: (await crmLeadsCount({ stage }, { signal })).items[0]?.total ?? 0,
			})),
		),
});
