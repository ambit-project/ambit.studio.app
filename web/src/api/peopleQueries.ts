import { queryOptions } from "@tanstack/react-query";
import { crmPeopleList } from "#/api/generated/crm/endpoints";

/** People who work in sales: a lead or a task can be given to them. */
export const salesPeopleQuery = queryOptions({
	queryKey: ["people", "sales"],
	queryFn: async ({ signal }) => {
		const { items } = await crmPeopleList(
			{ canOwnLeads: true, sort: "name", pageSize: 200 },
			{ signal },
		);
		return items.map(({ id, name }) => ({ value: id ?? "", name: name ?? "" }));
	},
	staleTime: 5 * 60_000,
});
