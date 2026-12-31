import { z } from "zod";
import type { Sorted } from "#/components/data/Table";

const text = z.string().optional().catch(undefined);

/** The address of the list. What is wrong in it is left out, because people send links to each other. */
export const companyFilters = z.object({
	search: text,
	country: text,
	industry: text,
	size: text,
	/** Me, nobody, or the id of a person. */
	responsible: z
		.union([z.enum(["me", "none"]), z.uuid()])
		.optional()
		.catch(undefined),
	sort: z
		.enum(["name", "countryName", "industryName", "responsibleName", "clientSince"])
		.optional()
		.catch(undefined),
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

export const isFiltered = ({ search, country, industry, size, responsible }: CompanyFilters) =>
	Boolean(search || country || industry || size || responsible);

/** What the API gets. The same address shows each person their own companies. */
export const toParams = (
	{ search, country, industry, size, responsible }: CompanyFilters,
	myId: string,
) => ({
	q: search,
	countryCode: country,
	industryCode: industry,
	sizeCode: size,
	responsibleId: responsible === "me" ? myId : responsible === "none" ? undefined : responsible,
	hasResponsible: responsible === "none" ? false : undefined,
});
