import { z } from "zod";
import type { Sorted } from "#/components/data/Table";

/** As in billing_app.payments. */
export const STATUSES = { received: "Received", withdrawn: "Withdrawn" } as const;

/** The address of the list. What is wrong in it is left out, because people send links to each other. */
export const paymentFilters = z.object({
	search: z.string().optional().catch(undefined),
	status: z.enum(["received", "withdrawn"]).optional().catch(undefined),
	sort: z.enum(["receivedOn", "clientName", "amount"]).optional().catch(undefined),
	desc: z.literal(true).optional().catch(undefined),
	page: z.int().min(2).optional().catch(undefined),
});

export type PaymentFilters = z.infer<typeof paymentFilters>;

type Sort = NonNullable<PaymentFilters["sort"]>;

/** The newest are first when the address says nothing. */
export const orderOf = ({ sort, desc }: PaymentFilters) =>
	sort ? { sort, desc } : ({ sort: "receivedOn", desc: true } as const);

export function sortedBy(filters: PaymentFilters, column: Sort): Sorted {
	const { sort, desc } = orderOf(filters);
	return sort !== column ? "none" : desc ? "descending" : "ascending";
}

/** A click on the same column turns the order around. */
export const sortChange = (filters: PaymentFilters, column: Sort): PaymentFilters => ({
	sort: column,
	desc: sortedBy(filters, column) === "ascending" ? true : undefined,
});
