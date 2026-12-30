import { z } from "zod";
import type { Sorted } from "#/components/data/Table";
import { KINDS, type Kind, STATUSES, type Status } from "#/features/billing/invoices/statuses";

/** The address of the list. What is wrong in it is left out, because people send links to each other. */
export const invoiceFilters = z.object({
	search: z.string().optional().catch(undefined),
	status: z
		.enum(Object.keys(STATUSES) as Status[])
		.optional()
		.catch(undefined),
	kind: z
		.enum(Object.keys(KINDS) as Kind[])
		.optional()
		.catch(undefined),
	sort: z
		.enum(["createdAt", "clientName", "issuedOn", "dueOn", "gross", "unpaid"])
		.optional()
		.catch(undefined),
	desc: z.literal(true).optional().catch(undefined),
	page: z.int().min(2).optional().catch(undefined),
});

export type InvoiceFilters = z.infer<typeof invoiceFilters>;

type Sort = NonNullable<InvoiceFilters["sort"]>;

/** The newest are first when the address says nothing. */
export const orderOf = ({ sort, desc }: InvoiceFilters) =>
	sort ? { sort, desc } : ({ sort: "createdAt", desc: true } as const);

export function sortedBy(filters: InvoiceFilters, column: Sort): Sorted {
	const { sort, desc } = orderOf(filters);
	return sort !== column ? "none" : desc ? "descending" : "ascending";
}

/** A click on the same column turns the order around. */
export const sortChange = (filters: InvoiceFilters, column: Sort): InvoiceFilters => ({
	sort: column,
	desc: sortedBy(filters, column) === "ascending" ? true : undefined,
});
