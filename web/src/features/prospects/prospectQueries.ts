import { keepPreviousData, queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import { crmCompaniesLikeProspect, crmCompaniesSearch } from "#/api/generated/crm/endpoints";
import {
	presalesProspectAssign,
	presalesProspectAttach,
	presalesProspectChangesList,
	presalesProspectConvert,
	presalesProspectCreate,
	presalesProspectReject,
	presalesProspectRelease,
	presalesProspectRestore,
	presalesProspectsCount,
	presalesProspectsGet,
	presalesProspectsList,
	presalesProspectTake,
	presalesProspectUpdate,
} from "#/api/generated/presales/endpoints";
import type {
	PresalesProspectAssignRequest,
	PresalesProspectAttachRequest,
	PresalesProspectConvertRequest,
	PresalesProspectCreateRequest,
	PresalesProspectRejectRequest,
	PresalesProspectsRow,
	PresalesProspectUpdateRequest,
} from "#/api/generated/presales/models";
import { newId } from "#/api/newId";
import { COMPANIES, PROSPECTS } from "#/api/queryKeys";
import { historyOptions } from "#/components/history/historyOptions";
import { PAGE_SIZE } from "#/components/lists/Paging";
import type { TotalQuery } from "#/components/lists/useTotal";
import { orderOf, type ProspectFilters, toParams } from "#/features/prospects/prospectFilters";

export function prospectsQuery(filters: ProspectFilters) {
	const params = { ...toParams(filters), ...orderOf(filters), page: filters.page };
	return queryOptions({
		queryKey: [...PROSPECTS, "list", params],
		queryFn: ({ signal }) => presalesProspectsList({ ...params, pageSize: PAGE_SIZE }, { signal }),
		placeholderData: keepPreviousData,
	});
}

export function prospectsTotal(filters: ProspectFilters): TotalQuery {
	const params = toParams(filters);
	return {
		queryKey: [...PROSPECTS, "count", params],
		queryFn: async () => (await presalesProspectsCount(params)).items[0]?.total ?? 0,
	};
}

export const prospectQuery = (id: string) =>
	queryOptions({
		queryKey: [...PROSPECTS, "one", id],
		queryFn: ({ signal }) => presalesProspectsGet(id, { signal }),
	});

/** The newest first. */
export const prospectChangesQuery = (prospectId: string) =>
	historyOptions([...PROSPECTS, prospectId], (paging, signal) =>
		presalesProspectChangesList({ prospectId, ...paging }, { signal }),
	);

export type FoundCompany = { id: string; name: string; taxId: string | null };

/** Companies of the CRM that may be the same one. Only for sales. */
export const similarCompaniesQuery = (prospectId: string) =>
	queryOptions({
		queryKey: [...COMPANIES, "like-prospect", prospectId],
		queryFn: async ({ signal }) =>
			(await crmCompaniesLikeProspect({ prospectId }, { signal })).items as FoundCompany[],
	});

export const companyChoiceQuery = (text: string) => ({
	queryKey: [...COMPANIES, "search", text],
	queryFn: async () => (await crmCompaniesSearch({ text })).items as FoundCompany[],
});

/** The newest version, also when an older one is in memory. */
export function useReadProspect() {
	const queryClient = useQueryClient();
	return (id: string) => queryClient.query({ ...prospectQuery(id), staleTime: 0 });
}

function useRefresh() {
	const queryClient = useQueryClient();
	return () =>
		Promise.all([
			queryClient.invalidateQueries({ queryKey: PROSPECTS }),
			// A prospect can become one of them, and what is like it depends on its name.
			queryClient.invalidateQueries({ queryKey: COMPANIES }),
		]);
}

export function useCreateProspect() {
	return useMutation({
		mutationFn: async (data: PresalesProspectCreateRequest) =>
			newId(await presalesProspectCreate(data)),
		onSuccess: useRefresh(),
	});
}

export function useChangeProspect() {
	return useMutation({
		mutationFn: (data: PresalesProspectUpdateRequest) => presalesProspectUpdate(data),
		onSuccess: useRefresh(),
	});
}

export function useAssignProspect() {
	return useMutation({
		mutationFn: (data: PresalesProspectAssignRequest) => presalesProspectAssign(data),
		onSuccess: useRefresh(),
	});
}

export function useRejectProspect() {
	return useMutation({
		mutationFn: (data: PresalesProspectRejectRequest) => presalesProspectReject(data),
		onSuccess: useRefresh(),
	});
}

/** Returns the new company. */
export function useConvertProspect() {
	return useMutation({
		mutationFn: async (data: PresalesProspectConvertRequest) =>
			newId({ id: (await presalesProspectConvert(data)).companyId }),
		onSuccess: useRefresh(),
	});
}

export function useAttachProspect() {
	return useMutation({
		mutationFn: (data: PresalesProspectAttachRequest) => presalesProspectAttach(data),
		onSuccess: useRefresh(),
	});
}

const SIMPLE = {
	take: presalesProspectTake,
	release: presalesProspectRelease,
	restore: presalesProspectRestore,
};

export type SimpleStep = keyof typeof SIMPLE;

/** Steps that need nothing more. Refreshes also after a refusal: somebody else was often faster. */
export function useSimpleStep() {
	return useMutation({
		mutationFn: ({
			prospect: { id, rowVersion },
			step,
		}: {
			prospect: PresalesProspectsRow;
			step: SimpleStep;
		}) => SIMPLE[step]({ id, rowVersion }),
		onSettled: useRefresh(),
	});
}
