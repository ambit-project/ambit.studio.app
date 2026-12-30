import { keepPreviousData, queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	crmCompaniesSearch,
	crmLeadAssign,
	crmLeadChangeStage,
	crmLeadCreate,
	crmLeadLose,
	crmLeadReopen,
	crmLeadStageHistoryList,
	crmLeadsCount,
	crmLeadsGet,
	crmLeadsList,
	crmLeadUpdate,
	crmLeadWin,
	crmPeopleList,
} from "#/api/generated/crm/endpoints";
import type {
	CrmLeadAssignRequest,
	CrmLeadCreateRequest,
	CrmLeadsRow,
	CrmLeadUpdateRequest,
} from "#/api/generated/crm/models";
import { newId } from "#/api/newId";
import { COMPANIES, LEADS } from "#/api/queryKeys";
import { PAGE_SIZE } from "#/components/lists/Paging";
import type { TotalQuery } from "#/components/lists/useTotal";
import { type LeadFilters, orderOf } from "#/features/leads/leadFilters";
import type { Stage } from "#/features/leads/stages";

const toParams = ({ search, owner, stage }: LeadFilters) => ({ q: search, ownerId: owner, stage });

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

/** People to whom a lead can be given. */
export const ownersQuery = queryOptions({
	queryKey: ["people", "owners"],
	queryFn: async ({ signal }) => {
		const { items } = await crmPeopleList(
			{ canOwnLeads: true, sort: "name", pageSize: 200 },
			{ signal },
		);
		return items.map(({ id, name }) => ({ value: id ?? "", name: name ?? "" }));
	},
	staleTime: 5 * 60_000,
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
