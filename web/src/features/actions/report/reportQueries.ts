import {
	infiniteQueryOptions,
	keepPreviousData,
	queryOptions,
	useMutation,
} from "@tanstack/react-query";
import {
	crmActionDelete,
	crmActionsByPerson,
	crmSalesActionsList,
} from "#/api/generated/crm/endpoints";
import type { CrmActionsByPersonRow } from "#/api/generated/crm/models";
import { ACTIONS } from "#/api/queryKeys";
import type { ActionKind } from "#/components/data/actionKinds";
import { useRefresh } from "#/features/actions/actionQueries";
import type { Period } from "#/features/actions/report/periods";

/** A function of the database cannot promise that a column is never empty. These never are. */
export type PersonWork = {
	[Name in keyof CrmActionsByPersonRow]: NonNullable<CrmActionsByPersonRow[Name]>;
};

export const workQuery = ({ first, last }: Period) =>
	queryOptions({
		queryKey: [...ACTIONS, "report", first, last],
		queryFn: async ({ signal }) =>
			(await crmActionsByPerson({ from: first, to: last }, { signal })).items as PersonWork[],
		placeholderData: keepPreviousData,
	});

export function doneQuery({ from, to }: Period, userId?: string, kind?: ActionKind) {
	const params = { happenedAtFrom: from, happenedAtTo: to, userId, kind };
	return infiniteQueryOptions({
		queryKey: [...ACTIONS, "done", params],
		queryFn: ({ pageParam, signal }) =>
			crmSalesActionsList(
				{ ...params, sort: "happenedAt", desc: true, pageSize: 20, page: pageParam },
				{ signal },
			),
		initialPageParam: 1,
		getNextPageParam: ({ hasMore }, _, page) => (hasMore ? page + 1 : undefined),
		placeholderData: keepPreviousData,
	});
}

export function useDeleteAction() {
	const refresh = useRefresh();
	return useMutation({
		mutationFn: (id: string) => crmActionDelete({ id }),
		// Also after a refusal: it often means that the page is out of date.
		onSettled: refresh,
	});
}
