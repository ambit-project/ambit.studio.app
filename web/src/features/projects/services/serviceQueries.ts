import { queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	deliveryProjectServicesGet,
	deliveryProjectServicesList,
	deliveryServiceAdd,
	deliveryServiceCancel,
	deliveryServiceFinish,
	deliveryServiceRenew,
	deliveryServiceUpdate,
} from "#/api/generated/delivery/endpoints";
import type {
	DeliveryProjectServicesRow,
	DeliveryServiceAddRequest,
	DeliveryServiceUpdateRequest,
} from "#/api/generated/delivery/models";
import { PROJECTS } from "#/api/queryKeys";
import { useRefreshProjects } from "#/features/projects/projectQueries";

export const servicesQuery = (projectId: string) =>
	queryOptions({
		queryKey: [...PROJECTS, "services", projectId],
		queryFn: ({ signal }) =>
			deliveryProjectServicesList({ projectId, sort: "createdAt", pageSize: 200 }, { signal }),
	});

/** The newest version, also when an older one is in memory. */
export function useReadService() {
	const queryClient = useQueryClient();
	return (id: string) =>
		queryClient.query({
			queryKey: [...PROJECTS, "service", id],
			queryFn: () => deliveryProjectServicesGet(id),
			staleTime: 0,
		});
}

export function useAddService() {
	return useMutation({
		mutationFn: (data: DeliveryServiceAddRequest) => deliveryServiceAdd(data),
		onSuccess: useRefreshProjects(),
	});
}

export function useChangeService() {
	return useMutation({
		mutationFn: (data: DeliveryServiceUpdateRequest) => deliveryServiceUpdate(data),
		onSuccess: useRefreshProjects(),
	});
}

const STEPS = {
	renew: deliveryServiceRenew,
	finish: deliveryServiceFinish,
	cancel: deliveryServiceCancel,
};

export type ServiceStep = keyof typeof STEPS;

/** Refreshes also after a refusal: it often means that the page is out of date. */
export function useServiceStep() {
	return useMutation({
		mutationFn: ({
			service: { id, rowVersion },
			step,
		}: {
			service: DeliveryProjectServicesRow;
			step: ServiceStep;
		}) => STEPS[step]({ id, rowVersion }),
		onSettled: useRefreshProjects(),
	});
}
