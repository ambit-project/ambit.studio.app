import {
	infiniteQueryOptions,
	keepPreviousData,
	queryOptions,
	useMutation,
	useQueryClient,
} from "@tanstack/react-query";
import {
	deliveryClientsGet,
	deliveryClientsSearch,
	deliveryProjectChangeStatus,
	deliveryProjectChangesList,
	deliveryProjectCreate,
	deliveryProjectStatusHistoryList,
	deliveryProjectsCount,
	deliveryProjectsGet,
	deliveryProjectsList,
	deliveryProjectUpdate,
} from "#/api/generated/delivery/endpoints";
import type {
	DeliveryProjectCreateRequest,
	DeliveryProjectsRow,
	DeliveryProjectUpdateRequest,
} from "#/api/generated/delivery/models";
import { newId } from "#/api/newId";
import { PROJECTS } from "#/api/queryKeys";
import { historyOptions } from "#/components/history/historyOptions";
import { PAGE_SIZE } from "#/components/lists/Paging";
import type { TotalQuery } from "#/components/lists/useTotal";
import { orderOf, type ProjectFilters } from "#/features/projects/projectFilters";
import type { Status } from "#/features/projects/statuses";

const toParams = ({ search, status, manager, client }: ProjectFilters) => ({
	q: search,
	...(status === "open" ? { isOpen: true } : { status }),
	clientId: client,
	managerId: manager,
});

export function projectsQuery(filters: ProjectFilters) {
	const params = { ...toParams(filters), ...orderOf(filters), page: filters.page };
	return queryOptions({
		queryKey: [...PROJECTS, "list", params],
		queryFn: ({ signal }) => deliveryProjectsList({ ...params, pageSize: PAGE_SIZE }, { signal }),
		placeholderData: keepPreviousData,
	});
}

export const projectsTotal = (filters: ProjectFilters): TotalQuery => ({
	queryKey: [...PROJECTS, "count", toParams(filters)],
	queryFn: async () => (await deliveryProjectsCount(toParams(filters))).items[0]?.total ?? 0,
});

export const projectQuery = (id: string) =>
	queryOptions({
		queryKey: [...PROJECTS, "one", id],
		queryFn: ({ signal }) => deliveryProjectsGet(id, { signal }),
	});

export const statusHistoryQuery = (projectId: string) =>
	queryOptions({
		queryKey: [...PROJECTS, "statuses", projectId],
		queryFn: ({ signal }) =>
			deliveryProjectStatusHistoryList(
				{ projectId, sort: "id", desc: true, pageSize: 200 },
				{ signal },
			),
	});

/** The newest first. */
export const projectChangesQuery = (projectId: string) =>
	historyOptions([...PROJECTS, projectId], (paging, signal) =>
		deliveryProjectChangesList({ projectId, ...paging }, { signal }),
	);

/** My open projects, for the home page. What ends first is first. */
export const myProjectsQuery = (managerId: string) =>
	infiniteQueryOptions({
		queryKey: [...PROJECTS, "mine", managerId],
		queryFn: ({ pageParam, signal }) =>
			deliveryProjectsList(
				{ managerId, isOpen: true, sort: "endsOn", pageSize: 8, page: pageParam },
				{ signal },
			),
		initialPageParam: 1,
		getNextPageParam: ({ hasMore }, _, page) => (hasMore ? page + 1 : undefined),
	});

export const clientQuery = (id: string) =>
	queryOptions({
		queryKey: ["delivery-clients", "one", id],
		queryFn: ({ signal }) => deliveryClientsGet(id, { signal }),
	});

export type FoundClient = { id: string; name: string };

/** Only active clients, from the copy that delivery has. */
export const clientChoiceQuery = (text: string) => ({
	queryKey: ["delivery-clients", "search", text],
	queryFn: async () => (await deliveryClientsSearch({ text })).items as FoundClient[],
});

/** The newest version, also when an older one is in memory. */
export function useReadProject() {
	const queryClient = useQueryClient();
	return (id: string) => queryClient.query({ ...projectQuery(id), staleTime: 0 });
}

/** The list shows what the services say, and a cancelled project cancels some of them. */
export function useRefreshProjects() {
	const queryClient = useQueryClient();
	return () => queryClient.invalidateQueries({ queryKey: PROJECTS });
}

export function useCreateProject() {
	return useMutation({
		mutationFn: async (data: DeliveryProjectCreateRequest) =>
			newId(await deliveryProjectCreate(data)),
		onSuccess: useRefreshProjects(),
	});
}

export function useChangeProject() {
	return useMutation({
		mutationFn: (data: DeliveryProjectUpdateRequest) => deliveryProjectUpdate(data),
		onSuccess: useRefreshProjects(),
	});
}

/** Refreshes also after a refusal: it often means that the page is out of date. */
export function useChangeStatus() {
	return useMutation({
		mutationFn: ({
			project: { id, rowVersion },
			status,
		}: {
			project: DeliveryProjectsRow;
			status: Status;
		}) => deliveryProjectChangeStatus({ id, rowVersion, status }),
		onSettled: useRefreshProjects(),
	});
}
