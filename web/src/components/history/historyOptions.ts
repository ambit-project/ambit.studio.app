import { infiniteQueryOptions } from "@tanstack/react-query";
import type { ChangeRow } from "#/components/history/changes";

type ChangePage = { items: ChangeRow[]; hasMore: boolean };

const NEWEST = { sort: "id", desc: true, pageSize: 20 } as const;

/** Pages of a history, the newest changes first. */
export const historyOptions = (
	queryKey: readonly string[],
	read: (paging: typeof NEWEST & { page: number }, signal: AbortSignal) => Promise<ChangePage>,
) =>
	infiniteQueryOptions({
		queryKey: [...queryKey, "changes"],
		queryFn: ({ pageParam, signal }) => read({ ...NEWEST, page: pageParam }, signal),
		initialPageParam: 1,
		getNextPageParam: ({ hasMore }, _, page) => (hasMore ? page + 1 : undefined),
	});
