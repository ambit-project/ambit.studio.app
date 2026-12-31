import { keepPreviousData, queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	crmCompaniesCount,
	crmCompaniesGet,
	crmCompaniesList,
	crmCompanyAssign,
	crmCompanyChangesList,
	crmCompanyCreate,
	crmCompanyUpdate,
} from "#/api/generated/crm/endpoints";
import type {
	CrmCompanyAssignRequest,
	CrmCompanyCreateRequest,
	CrmCompanyUpdateRequest,
} from "#/api/generated/crm/models";
import { newId } from "#/api/newId";
import { COMPANIES, LEADS } from "#/api/queryKeys";
import { historyOptions } from "#/components/history/historyOptions";
import { PAGE_SIZE } from "#/components/lists/Paging";
import type { TotalQuery } from "#/components/lists/useTotal";
import { type CompanyFilters, toParams } from "#/features/companies/companyFilters";

export const companiesQuery = (
	{ sort = "name", desc, page, ...filters }: CompanyFilters,
	myId: string,
) => {
	const params = { ...toParams(filters, myId), sort, desc, page, pageSize: PAGE_SIZE };
	return queryOptions({
		queryKey: [...COMPANIES, "list", params],
		queryFn: ({ signal }) => crmCompaniesList(params, { signal }),
		placeholderData: keepPreviousData,
	});
};

export const companiesTotal = (filters: CompanyFilters, myId: string): TotalQuery => {
	const params = toParams(filters, myId);
	return {
		queryKey: [...COMPANIES, "count", params],
		queryFn: async () => (await crmCompaniesCount(params)).items[0]?.total ?? 0,
	};
};

export const companyQuery = (id: string) =>
	queryOptions({
		queryKey: [...COMPANIES, "one", id],
		queryFn: ({ signal }) => crmCompaniesGet(id, { signal }),
	});

/** The newest first. */
export const companyChangesQuery = (companyId: string) =>
	historyOptions([...COMPANIES, companyId], (paging, signal) =>
		crmCompanyChangesList({ companyId, ...paging }, { signal }),
	);

/** The newest version, also when an older one is in memory. */
export function useReadCompany(id: string) {
	const queryClient = useQueryClient();
	return () => queryClient.query({ ...companyQuery(id), staleTime: 0 });
}

function useRefresh() {
	const queryClient = useQueryClient();
	return () =>
		Promise.all([
			queryClient.invalidateQueries({ queryKey: COMPANIES }),
			// They show the name of the company.
			queryClient.invalidateQueries({ queryKey: LEADS }),
		]);
}

export function useCreateCompany() {
	return useMutation({
		mutationFn: async (data: CrmCompanyCreateRequest) => newId(await crmCompanyCreate(data)),
		onSuccess: useRefresh(),
	});
}

export function useChangeCompany() {
	return useMutation({
		mutationFn: (data: CrmCompanyUpdateRequest) => crmCompanyUpdate(data),
		onSuccess: useRefresh(),
	});
}

export function useAssignCompany() {
	return useMutation({
		mutationFn: (data: CrmCompanyAssignRequest) => crmCompanyAssign(data),
		// Also after a refusal, because somebody else may have been first.
		onSettled: useRefresh(),
	});
}
