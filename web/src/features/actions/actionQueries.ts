import {
	infiniteQueryOptions,
	queryOptions,
	useMutation,
	useQueryClient,
} from "@tanstack/react-query";
import {
	crmActionLog,
	crmActionsByPerson,
	crmCompaniesGet,
	crmCompaniesRecent,
	crmCompaniesSearch,
	crmCompanyChoose,
	crmLeadsList,
	crmSalesActionsList,
} from "#/api/generated/crm/endpoints";
import type { CrmActionLogRequest } from "#/api/generated/crm/models";
import { ACTIONS, COMPANIES, LEADS } from "#/api/queryKeys";
import { dayInPoland } from "#/components/data/dates";

export type FoundCompany = { id: string; name: string; taxId: string | null };

/** The most companies on the list of choices. */
const CHOICES = 25;

/** Without a text: with which companies this person has worked lately, and then the newest ones. */
export const companyChoiceQuery = (text: string) => ({
	queryKey: [...ACTIONS, "companies", text],
	queryFn: async () =>
		(text
			? await crmCompaniesSearch({ text, limit: CHOICES })
			: await crmCompaniesRecent({ limit: CHOICES })
		).items as FoundCompany[],
});

export const companyQuery = (id: string) =>
	queryOptions({
		queryKey: [...COMPANIES, "one", id],
		queryFn: ({ signal }) => crmCompaniesGet(id, { signal }),
	});

/** What has been done, the latest first. */
export const actionsQuery = (companyId: string | undefined) =>
	infiniteQueryOptions({
		queryKey: [...ACTIONS, "list", companyId],
		queryFn: ({ pageParam, signal }) =>
			crmSalesActionsList(
				{ companyId, sort: "happenedAt", desc: true, pageSize: 20, page: pageParam },
				{ signal },
			),
		initialPageParam: 1,
		getNextPageParam: ({ hasMore }, _, page) => (hasMore ? page + 1 : undefined),
	});

/** About which an action can be. */
export const openLeadsQuery = (companyId: string) =>
	queryOptions({
		queryKey: [...LEADS, "open", companyId],
		queryFn: ({ signal }) =>
			crmLeadsList(
				{ companyId, stageIn: "new,contacted,offer", sort: "createdAt", desc: true, pageSize: 200 },
				{ signal },
			),
	});

/** What this person has done today. */
export const todayQuery = (person: string) =>
	queryOptions({
		queryKey: [...ACTIONS, "today", person],
		queryFn: async ({ signal }) => {
			const today = dayInPoland(new Date());
			const { items } = await crmActionsByPerson({ from: today, to: today }, { signal });
			return items.find(({ userId }) => userId === person) ?? null;
		},
	});

export function useRefresh() {
	const queryClient = useQueryClient();
	return () => queryClient.invalidateQueries({ queryKey: ACTIONS });
}

/** Without waiting for it and without an error: only the order of suggestions depends on it. */
export function useRememberCompany() {
	return useMutation({
		mutationFn: (companyId: string) => crmCompanyChoose({ companyId }),
		onSuccess: useRefresh(),
	});
}

export function useLogAction() {
	return useMutation({
		mutationFn: (data: CrmActionLogRequest) => crmActionLog(data),
		onSuccess: useRefresh(),
	});
}
