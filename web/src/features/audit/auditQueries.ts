import { infiniteQueryOptions, keepPreviousData, queryOptions } from "@tanstack/react-query";
import { allPages } from "#/api/allPages";
import {
	auditChangesCount,
	auditChangesList,
	auditOperation,
	auditPeopleList,
} from "#/api/generated/audit/endpoints";
import { AUDIT } from "#/api/queryKeys";
import { historyOptions } from "#/components/history/historyOptions";
import { PAGE_SIZE } from "#/components/lists/Paging";
import type { TotalQuery } from "#/components/lists/useTotal";
import { type AuditFilters, toParams } from "#/features/audit/auditFilters";
import { type Change, toChange } from "#/features/audit/changes";

/** The newest first. */
export function changesQuery(filters: AuditFilters) {
	const params = { ...toParams(filters), page: filters.page };
	return queryOptions({
		queryKey: [...AUDIT, "list", params],
		queryFn: async ({ signal }) => {
			const { items, hasMore } = await auditChangesList(
				{ ...params, sort: "changedAt", desc: true, pageSize: PAGE_SIZE },
				{ signal },
			);
			return { items: items.map(toChange), hasMore };
		},
		placeholderData: keepPreviousData,
	});
}

export function changesTotal(filters: AuditFilters): TotalQuery {
	const params = toParams(filters);
	return {
		queryKey: [...AUDIT, "count", params],
		queryFn: async () => (await auditChangesCount(params)).items[0]?.total ?? 0,
	};
}

/** Everybody by their id, in the order of their names, also people who no longer work here. */
export const auditPeopleQuery = queryOptions({
	queryKey: [...AUDIT, "people"],
	queryFn: async ({ signal }) => {
		const items = await allPages((after) =>
			auditPeopleList({ sort: "name", pageSize: 200, after }, { signal }),
		);
		return new Map(items.map(({ id, name }) => [id ?? "", name ?? ""]));
	},
	staleTime: 5 * 60_000,
});

/** All that was changed together with this one, a part at a time. */
export const operationQuery = (changeId: number) =>
	infiniteQueryOptions({
		queryKey: [...AUDIT, "operation", changeId],
		queryFn: async ({ pageParam, signal }) => {
			const { items } = await auditOperation({ changeId, afterId: pageParam }, { signal });
			return { changes: items.map(toChange), total: items[0]?.total ?? 0 };
		},
		initialPageParam: 0,
		getNextPageParam: ({ changes, total }, pages) =>
			pages.reduce((sum, page) => sum + page.changes.length, 0) < total
				? changes.at(-1)?.id
				: undefined,
		// What was written together never changes.
		staleTime: Number.POSITIVE_INFINITY,
	});

/** The whole history of one record, without its parts, which are records of their own. */
export function recordQuery({ table, rowId }: Pick<Change, "table" | "rowId">) {
	const [tableSchema, tableName] = table.split(".");
	return historyOptions([...AUDIT, "record", table, rowId], async (paging, signal) => {
		const { items, hasMore } = await auditChangesList(
			{ tableSchema, tableName, rowId, ...paging },
			{ signal },
		);
		return { items: items.map(toChange), hasMore };
	});
}
