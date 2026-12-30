import { z } from "zod";
import type { Sorted } from "#/components/data/Table";

const text = z.string().optional().catch(undefined);

/** The address of the list. What is wrong in it is left out, because people send links to each other. */
export const companyFilters = z.object({
	search: text,
	country: text,
	industry: text,
	size: text,
	sort: z.enum(["name", "countryName", "industryName", "clientSince"]).optional().catch(undefined),
	desc: z.literal(true).optional().catch(undefined),
	page: z.int().min(2).optional().catch(undefined),
});

export type CompanyFilters = z.infer<typeof companyFilters>;

type Sort = NonNullable<CompanyFilters["sort"]>;

/** The list is by name when the address says nothing. */
export const sortedBy = ({ sort = "name", desc }: CompanyFilters, column: Sort): Sorted =>
	sort !== column ? "none" : desc ? "descending" : "ascending";

/** A click on the same column turns the order around. */
export const sortChange = (filters: CompanyFilters, column: Sort): CompanyFilters => ({
	sort: column === "name" ? undefined : column,
	desc: sortedBy(filters, column) === "ascending" ? true : undefined,
});

export const isFiltered = ({ search, country, industry, size }: CompanyFilters) =>
	Boolean(search || country || industry || size);
