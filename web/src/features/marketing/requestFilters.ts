import { z } from "zod";
import type { Sorted } from "#/components/data/Table";
import { KINDS, type Kind, STATUSES, type Status } from "#/features/marketing/requests";

/** The address of the list. What is wrong in it is left out, because people send links to each other. */
export const requestFilters = z.object({
	search: z.string().optional().catch(undefined),
	status: z
		.enum(Object.keys(STATUSES) as Status[])
		.optional()
		.catch(undefined),
	kind: z
		.enum(Object.keys(KINDS) as Kind[])
		.optional()
		.catch(undefined),
	/** What this person ordered, or what they work on. Somebody can have both roles. */
	mine: z.enum(["ordered", "taken"]).optional().catch(undefined),
	sort: z.enum(["title", "dueOn", "orderedByName", "assigneeName"]).optional().catch(undefined),
	desc: z.literal(true).optional().catch(undefined),
	page: z.int().min(2).optional().catch(undefined),
});

export type RequestFilters = z.infer<typeof requestFilters>;

type Sort = NonNullable<RequestFilters["sort"]>;

/** The newest are first when the address says nothing. */
export const orderOf = ({ sort, desc }: RequestFilters) =>
	sort ? { sort, desc } : ({ sort: "createdAt", desc: true } as const);

export const sortedBy = ({ sort, desc }: RequestFilters, column: Sort): Sorted =>
	sort !== column ? "none" : desc ? "descending" : "ascending";

/** A click on the same column turns the order around. */
export const sortChange = (filters: RequestFilters, column: Sort): RequestFilters => ({
	sort: column,
	desc: sortedBy(filters, column) === "ascending" ? true : undefined,
});

export const isFiltered = ({ search, status, kind, mine }: RequestFilters) =>
	Boolean(search || status || kind || mine);

/** What the API gets. The same address shows each person their own requests. */
export const toParams = ({ search, status, kind, mine }: RequestFilters, myId: string) => ({
	q: search,
	status,
	kind,
	orderedBy: mine === "ordered" ? myId : undefined,
	assigneeId: mine === "taken" ? myId : undefined,
});
