import { queryOptions } from "@tanstack/react-query";
import { crmCompaniesCount, crmLeadsCount } from "#/api/generated/crm/endpoints";
import { COMPANIES, LEADS } from "#/api/queryKeys";
import { startInPoland } from "#/components/data/months";

export const companiesCountQuery = queryOptions({
	queryKey: [...COMPANIES, "count", {}],
	queryFn: async () => (await crmCompaniesCount({})).items[0]?.total ?? 0,
});

/** Leads that were won and lost in a year. A person sees only their own, and a manager all. */
export const closedLeadsQuery = (year: number) =>
	queryOptions({
		queryKey: [...LEADS, "count", "closed", year],
		queryFn: async ({ signal }) => {
			const range = {
				closedAtFrom: startInPoland(`${year}-01-01`),
				closedAtTo: startInPoland(`${year + 1}-01-01`),
			};
			const [won, lost] = await Promise.all(
				["won", "lost"].map(
					async (stage) =>
						(await crmLeadsCount({ ...range, stage }, { signal })).items[0]?.total ?? 0,
				),
			);
			return { won: won ?? 0, lost: lost ?? 0 };
		},
	});
