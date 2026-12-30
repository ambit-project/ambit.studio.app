import { z } from "zod";
import type { Sorted } from "#/components/data/Table";

/** The address of the list. What is wrong in it is left out, because people send links to each other. */
export const clientFilters = z.object({
	search: z.string().optional().catch(undefined),
	projects: z.enum(["some", "none"]).optional().catch(undefined),
	sort: z.enum(["name", "projectsCount"]).optional().catch(undefined),
	desc: z.literal(true).optional().catch(undefined),
	page: z.int().min(2).optional().catch(undefined),
});

export type ClientFilters = z.infer<typeof clientFilters>;

type Sort = NonNullable<ClientFilters["sort"]>;

/** The list is by name when the address says nothing. */
export const sortedBy = ({ sort = "name", desc }: ClientFilters, column: Sort): Sorted =>
	sort !== column ? "none" : desc ? "descending" : "ascending";

/** A click on the same column turns the order around. */
export const sortChange = (filters: ClientFilters, column: Sort): ClientFilters => ({
	sort: column === "name" ? undefined : column,
	desc: sortedBy(filters, column) === "ascending" ? true : undefined,
});
