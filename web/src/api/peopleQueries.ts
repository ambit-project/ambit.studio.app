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

/** Names of everybody by their id, also of people who no longer work here. */
export const namesQuery = queryOptions({
	queryKey: ["people", "names"],
	queryFn: async ({ signal }) => {
		const { items } = await crmPeopleList({ sort: "name", pageSize: 200 }, { signal });
		return new Map(items.map(({ id, name }) => [id ?? "", name ?? ""]));
	},
	staleTime: 5 * 60_000,
});
