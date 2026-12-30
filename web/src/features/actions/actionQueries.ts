import { queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	crmActionLog,
	crmActionsByPerson,
	crmCompaniesGet,
	crmCompaniesRecent,
	crmCompaniesSearch,
	crmCompanyChoose,
	crmContactsList,
	crmLeadsList,
	crmSalesActionsList,
} from "#/api/generated/crm/endpoints";
import type { CrmActionLogRequest } from "#/api/generated/crm/models";
import { ACTIONS, COMPANIES, CONTACTS, LEADS } from "#/api/queryKeys";
import { dayInPoland } from "#/components/data/dates";

export type FoundCompany = { id: string; name: string; taxId: string | null };

/** With which companies this person has worked lately, the latest first. */
export const recentCompaniesQuery = queryOptions({
	queryKey: [...ACTIONS, "companies"],
	queryFn: async ({ signal }) =>
		(await crmCompaniesRecent(undefined, { signal })).items as FoundCompany[],
});

/** Without a text there are the recent ones, and for somebody new the first ones. */
export const companyChoiceQuery = (text: string) => ({
	queryKey: [...ACTIONS, "choice", text],
	queryFn: async () => {
		const recent = text ? [] : (await crmCompaniesRecent()).items;
		return (
			recent.length > 0 ? recent : (await crmCompaniesSearch({ text })).items
		) as FoundCompany[];
	},
});

export const companyQuery = (id: string) =>
	queryOptions({
		queryKey: [...COMPANIES, "one", id],
		queryFn: ({ signal }) => crmCompaniesGet(id, { signal }),
	});

/** Whom to call. The rest is on the page of the company. */
export const firstContactsQuery = (companyId: string) =>
	queryOptions({
		queryKey: [...CONTACTS, companyId, "first"],
		queryFn: ({ signal }) => crmContactsList({ companyId, sort: "name", pageSize: 3 }, { signal }),
	});

export const latestActionsQuery = (companyId: string) =>
	queryOptions({
		queryKey: [...ACTIONS, "latest", companyId],
		queryFn: ({ signal }) =>
			crmSalesActionsList({ companyId, sort: "happenedAt", desc: true, pageSize: 3 }, { signal }),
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

function useRefresh() {
	const queryClient = useQueryClient();
	return () => queryClient.invalidateQueries({ queryKey: ACTIONS });
}

/** Without waiting for it and without an error: only the list of recent companies depends on it. */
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
