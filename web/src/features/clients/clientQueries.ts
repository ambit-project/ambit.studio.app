import { keepPreviousData, queryOptions } from "@tanstack/react-query";
import { deliveryClientsCount, deliveryClientsList } from "#/api/generated/delivery/endpoints";
import { PROJECTS } from "#/api/queryKeys";
import { PAGE_SIZE } from "#/components/lists/Paging";
import type { TotalQuery } from "#/components/lists/useTotal";
import type { ClientFilters } from "#/features/clients/clientFilters";

/** The key is of projects, because the list counts them. */
export const clientsQuery = ({ search, projects, sort = "name", desc, page }: ClientFilters) => {
	const params = {
		q: search,
		projectsCount: projects === "none" ? 0 : undefined,
		projectsCountFrom: projects === "some" ? 1 : undefined,
		sort,
		desc,
		page,
	};
	return queryOptions({
		queryKey: [...PROJECTS, "clients", params],
		queryFn: ({ signal }) => deliveryClientsList({ ...params, pageSize: PAGE_SIZE }, { signal }),
		placeholderData: keepPreviousData,
	});
};

export function clientsTotal({ search, projects }: ClientFilters): TotalQuery {
	const params = { q: search, hasProjects: projects && projects === "some" };
	return {
		queryKey: [...PROJECTS, "clients-count", params],
		queryFn: async () => (await deliveryClientsCount(params)).items[0]?.total ?? 0,
	};
}
