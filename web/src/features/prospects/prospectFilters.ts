import { z } from "zod";
import type { Sorted } from "#/components/data/Table";
import {
	STATUSES,
	type Status,
	TEMPERATURES,
	type Temperature,
} from "#/features/prospects/prospects";

/** The address of the list. What is wrong in it is left out, because people send links to each other. */
export const prospectFilters = z.object({
	search: z.string().optional().catch(undefined),
	/** Without it only those with something to do, so the rejected ones do not stand in the way. */
	status: z
		.enum([...(Object.keys(STATUSES) as Status[]), "all"])
		.optional()
		.catch(undefined),
	temperature: z
		.enum(Object.keys(TEMPERATURES) as Temperature[])
		.optional()
		.catch(undefined),
	taker: z.uuid().optional().catch(undefined),
	author: z.uuid().optional().catch(undefined),
	sort: z.enum(["name", "temperature", "takerName"]).optional().catch(undefined),
	desc: z.literal(true).optional().catch(undefined),
	page: z.int().min(2).optional().catch(undefined),
});

export type ProspectFilters = z.infer<typeof prospectFilters>;

type Sort = NonNullable<ProspectFilters["sort"]>;

/** The newest are first when the address says nothing. */
export const orderOf = ({ sort, desc }: ProspectFilters) =>
	sort ? { sort, desc } : ({ sort: "createdAt", desc: true } as const);

export const sortedBy = ({ sort, desc }: ProspectFilters, column: Sort): Sorted =>
	sort !== column ? "none" : desc ? "descending" : "ascending";

/** A click on the same column turns the order around. */
export const sortChange = (filters: ProspectFilters, column: Sort): ProspectFilters => ({
	sort: column,
	desc: sortedBy(filters, column) === "ascending" ? true : undefined,
});

export const isFiltered = ({ search, status, temperature, taker, author }: ProspectFilters) =>
	Boolean(search || (status && status !== "all") || temperature || taker || author);

/** What the API gets. */
export const toParams = ({ search, status, temperature, taker, author }: ProspectFilters) => ({
	q: search,
	temperature,
	status: status === "all" ? undefined : status,
	isOpen: status ? undefined : true,
	takerId: taker,
	createdBy: author,
});
