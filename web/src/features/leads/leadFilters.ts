import { z } from "zod";
import type { Sorted } from "#/components/data/Table";
import { STAGES, type Stage } from "#/features/leads/stages";

/** The address of the leads. What is wrong in it is left out, because people send links to each other. */
export const leadFilters = z.object({
	/** Without it there is the board. */
	view: z.literal("list").optional().catch(undefined),
	search: z.string().optional().catch(undefined),
	owner: z.guid().optional().catch(undefined),
	/** Only on the list. The board has all open stages. */
	stage: z
		.enum(Object.keys(STAGES) as [Stage, ...Stage[]])
		.optional()
		.catch(undefined),
	/** Only on the list, where the sales report leads. A month in Poland, e.g. 2026-12. */
	closed: z
		.string()
		.regex(/^20\d\d-(0[1-9]|1[0-2])$/)
		.optional()
		.catch(undefined),
	currency: z.enum(["PLN", "EUR", "USD"]).optional().catch(undefined),
	sort: z
		.enum(["title", "companyName", "ownerName", "nextStepAt", "createdAt"])
		.optional()
		.catch(undefined),
	desc: z.literal(true).optional().catch(undefined),
	page: z.int().min(2).optional().catch(undefined),
});

export type LeadFilters = z.infer<typeof leadFilters>;

type Sort = NonNullable<LeadFilters["sort"]>;

/** The newest are first when the address says nothing. */
export const orderOf = ({ sort, desc }: LeadFilters) =>
	sort ? { sort, desc } : ({ sort: "createdAt", desc: true } as const);

export function sortedBy(filters: LeadFilters, column: Sort): Sorted {
	const { sort, desc } = orderOf(filters);
	return sort !== column ? "none" : desc ? "descending" : "ascending";
}

/** A click on the same column turns the order around. */
export const sortChange = (filters: LeadFilters, column: Sort): LeadFilters => ({
	sort: column,
	desc: sortedBy(filters, column) === "ascending" ? true : undefined,
});
