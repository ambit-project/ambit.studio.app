import { queryOptions, useQuery } from "@tanstack/react-query";
import {
	crmCompanySizesList,
	crmCountriesList,
	crmIndustriesList,
} from "#/api/generated/crm/endpoints";

type Entry = { code: string; name: string; isActive: boolean };

/** All of them on one page, in the order that the database gives them. */
const WHOLE = { sort: "position", pageSize: 200 } as const;

const dictionariesQuery = queryOptions({
	queryKey: ["dictionaries"],
	queryFn: async ({ signal }) => {
		const [countries, industries, sizes] = await Promise.all([
			crmCountriesList(WHOLE, { signal }),
			crmIndustriesList(WHOLE, { signal }),
			crmCompanySizesList(WHOLE, { signal }),
		]);
		return { countries: countries.items, industries: industries.items, sizes: sizes.items };
	},
	// They change with a new version of the system.
	staleTime: 60 * 60_000,
});

const NOTHING: Record<"countries" | "industries" | "sizes", Entry[]> = {
	countries: [],
	industries: [],
	sizes: [],
};

export const useDictionaries = () => useQuery(dictionariesQuery).data ?? NOTHING;

/** What can be chosen now, and what the company already has although nobody can choose it any more. */
export const choices = (entries: Entry[], current?: string) =>
	entries
		.filter(({ code, isActive }) => isActive || code === current)
		.map(({ code, name }) => ({ value: code, name }));
