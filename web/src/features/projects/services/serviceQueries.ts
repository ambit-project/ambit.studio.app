import { keepPreviousData, queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	deliveryChargesList,
	deliveryProjectServicesGet,
	deliveryProjectServicesList,
	deliveryRenewals,
	deliveryServiceAdd,
	deliveryServiceCancel,
	deliveryServiceFinish,
	deliveryServiceRenew,
	deliveryServicesRenewMonthly,
	deliveryServiceUpdate,
} from "#/api/generated/delivery/endpoints";
import type {
	DeliveryRenewalsRow,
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

export const chargesQuery = (projectId: string) =>
	queryOptions({
		queryKey: [...PROJECTS, "charges", projectId],
		queryFn: ({ signal }) =>
			deliveryChargesList({ projectId, sort: "createdAt", desc: true, pageSize: 200 }, { signal }),
	});

/** What has to be renewed in the next days, and what is late. The first to pay for is first. */
export const renewalsQuery = (days: number) =>
	queryOptions({
		queryKey: [...PROJECTS, "renewals", days],
		queryFn: async ({ signal }) => (await deliveryRenewals({ days }, { signal })).items,
		placeholderData: keepPreviousData,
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

export function useRenewMonthly() {
	return useMutation({
		mutationFn: () => deliveryServicesRenewMonthly({}),
		onSettled: useRefreshProjects(),
	});
}

const STEPS = {
	renew: deliveryServiceRenew,
	finish: deliveryServiceFinish,
	cancel: deliveryServiceCancel,
};

export type ServiceStep = keyof typeof STEPS;

/** What a step needs to know, on the page of a project and on the list of renewals. */
export type SteppedService = Pick<
	DeliveryRenewalsRow,
	"id" | "name" | "renewsOn" | "billing" | "netPrice" | "currencyCode" | "rowVersion"
>;

/** Refreshes also after a refusal: it often means that the page is out of date. */
export function useServiceStep() {
	return useMutation({
		mutationFn: ({
			service: { id, rowVersion },
			step,
		}: {
			service: SteppedService;
			step: ServiceStep;
		}) => STEPS[step]({ id, rowVersion }),
		onSettled: useRefreshProjects(),
	});
}
