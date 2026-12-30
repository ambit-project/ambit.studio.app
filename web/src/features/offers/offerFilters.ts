import { z } from "zod";
import type { Sorted } from "#/components/data/Table";
import { STATUSES, type Status } from "#/features/offers/statuses";

/** The address of the list. What is wrong in it is left out, because people send links to each other. */
export const offerFilters = z.object({
	search: z.string().optional().catch(undefined),
	status: z
		.enum(Object.keys(STATUSES) as Status[])
		.optional()
		.catch(undefined),
	sort: z.enum(["createdAt", "companyName", "validUntil", "net"]).optional().catch(undefined),
	desc: z.literal(true).optional().catch(undefined),
	page: z.int().min(2).optional().catch(undefined),
});

export type OfferFilters = z.infer<typeof offerFilters>;

type Sort = NonNullable<OfferFilters["sort"]>;

/** The newest are first when the address says nothing. */
export const orderOf = ({ sort, desc }: OfferFilters) =>
	sort ? { sort, desc } : ({ sort: "createdAt", desc: true } as const);

export function sortedBy(filters: OfferFilters, column: Sort): Sorted {
	const { sort, desc } = orderOf(filters);
	return sort !== column ? "none" : desc ? "descending" : "ascending";
}

/** A click on the same column turns the order around. */
export const sortChange = (filters: OfferFilters, column: Sort): OfferFilters => ({
	sort: column,
	desc: sortedBy(filters, column) === "ascending" ? true : undefined,
});
