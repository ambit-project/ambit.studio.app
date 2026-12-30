import { keepPreviousData, queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	crmCompaniesCount,
	crmCompaniesGet,
	crmCompaniesList,
	crmCompanyChangesList,
	crmCompanyCreate,
	crmCompanyUpdate,
} from "#/api/generated/crm/endpoints";
import type { CrmCompanyCreateRequest, CrmCompanyUpdateRequest } from "#/api/generated/crm/models";
import { newId } from "#/api/newId";
import { COMPANIES, LEADS } from "#/api/queryKeys";
import { historyOptions } from "#/components/history/historyOptions";
import { PAGE_SIZE } from "#/components/lists/Paging";
import type { TotalQuery } from "#/components/lists/useTotal";
import type { CompanyFilters } from "#/features/companies/companyFilters";

const toParams = ({ search, country, industry, size }: CompanyFilters) => ({
	q: search,
	countryCode: country,
	industryCode: industry,
	sizeCode: size,
});

export const companiesQuery = ({ sort = "name", desc, page, ...filters }: CompanyFilters) =>
	queryOptions({
		queryKey: [...COMPANIES, "list", { sort, desc, page, ...filters }],
		queryFn: ({ signal }) =>
			crmCompaniesList({ ...toParams(filters), sort, desc, page, pageSize: PAGE_SIZE }, { signal }),
		placeholderData: keepPreviousData,
	});

export const companiesTotal = (filters: CompanyFilters): TotalQuery => ({
	queryKey: [...COMPANIES, "count", toParams(filters)],
	queryFn: async () => (await crmCompaniesCount(toParams(filters))).items[0]?.total ?? 0,
});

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
