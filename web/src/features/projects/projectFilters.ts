import { z } from "zod";
import type { Sorted } from "#/components/data/Table";
import { STATUSES, type Status } from "#/features/projects/statuses";

/** The address of the list. What is wrong in it is left out, because people send links to each other. */
export const projectFilters = z.object({
	search: z.string().optional().catch(undefined),
	/** Open is planned, active or on hold. */
	status: z
		.enum(["open", ...(Object.keys(STATUSES) as Status[])])
		.optional()
		.catch(undefined),
	manager: z.guid().optional().catch(undefined),
	/** Where the list of clients leads. */
	client: z.guid().optional().catch(undefined),
	sort: z
		.enum(["createdAt", "name", "clientName", "managerName", "endsOn", "nextRenewalOn"])
		.optional()
		.catch(undefined),
	desc: z.literal(true).optional().catch(undefined),
	page: z.int().min(2).optional().catch(undefined),
});

export type ProjectFilters = z.infer<typeof projectFilters>;

type Sort = NonNullable<ProjectFilters["sort"]>;

/** The newest are first when the address says nothing. */
export const orderOf = ({ sort, desc }: ProjectFilters) =>
	sort ? { sort, desc } : ({ sort: "createdAt", desc: true } as const);

export function sortedBy(filters: ProjectFilters, column: Sort): Sorted {
	const { sort, desc } = orderOf(filters);
	return sort !== column ? "none" : desc ? "descending" : "ascending";
}

/** A click on the same column turns the order around. */
export const sortChange = (filters: ProjectFilters, column: Sort): ProjectFilters => ({
	sort: column,
	desc: sortedBy(filters, column) === "ascending" ? true : undefined,
});

export const isFiltered = ({ search, status, manager, client }: ProjectFilters) =>
	Boolean(search || status || manager || client);
