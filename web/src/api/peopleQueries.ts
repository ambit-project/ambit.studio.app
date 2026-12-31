import { queryOptions } from "@tanstack/react-query";
import { allPages } from "#/api/allPages";
import { crmPeopleList } from "#/api/generated/crm/endpoints";
import { deliveryPeopleList } from "#/api/generated/delivery/endpoints";
import { presalesPeopleList } from "#/api/generated/presales/endpoints";

/** People who work in sales: a lead or a task can be given to them. */
export const salesPeopleQuery = queryOptions({
	queryKey: ["people", "sales"],
	queryFn: async ({ signal }) => {
		const items = await allPages((after) =>
			crmPeopleList({ canOwnLeads: true, sort: "name", pageSize: 200, after }, { signal }),
		);
		return items.map(({ id, name }) => ({ value: id ?? "", name: name ?? "" }));
	},
	staleTime: 5 * 60_000,
});

/** Names of everybody by their id, also of people who no longer work here. */
export const namesQuery = queryOptions({
	queryKey: ["people", "names"],
	queryFn: async ({ signal }) => {
		const items = await allPages((after) =>
			crmPeopleList({ sort: "name", pageSize: 200, after }, { signal }),
		);
		return new Map(items.map(({ id, name }) => [id ?? "", name ?? ""]));
	},
	staleTime: 5 * 60_000,
});

/** People who work on projects. Delivery has its own list, because not everybody there may look into the CRM. */
export const projectPeopleQuery = queryOptions({
	queryKey: ["people", "projects"],
	queryFn: async ({ signal }) => {
		const items = await allPages((after) =>
			deliveryPeopleList({ canLeadProjects: true, sort: "name", pageSize: 200, after }, { signal }),
		);
		return items.map(({ id, name }) => ({ value: id ?? "", name: name ?? "" }));
	},
	staleTime: 5 * 60_000,
});

/** People who add prospects or take them. Pre-sales may not look into the CRM, so it has its own list. */
export const prospectPeopleQuery = queryOptions({
	queryKey: ["people", "prospects"],
	queryFn: async ({ signal }) => {
		const items = await allPages((after) =>
			presalesPeopleList({ sort: "name", pageSize: 200, after }, { signal }),
		);
		return items.map(({ id, name, canTake }) => ({
			value: id ?? "",
			name: name ?? "",
			canTake: canTake === true,
		}));
	},
	staleTime: 5 * 60_000,
});

/** The same names as in the CRM, for people who see only projects. */
export const deliveryNamesQuery = queryOptions({
	queryKey: ["people", "delivery-names"],
	queryFn: async ({ signal }) => {
		const items = await allPages((after) =>
			deliveryPeopleList({ sort: "name", pageSize: 200, after }, { signal }),
		);
		return new Map(items.map(({ id, name }) => [id ?? "", name ?? ""]));
	},
	staleTime: 5 * 60_000,
});
