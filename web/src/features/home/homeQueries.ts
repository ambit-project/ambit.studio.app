import { queryOptions } from "@tanstack/react-query";
import { crmDashboard } from "#/api/generated/crm/endpoints";
import { deliveryDashboard } from "#/api/generated/delivery/endpoints";
import { LEADS, PROJECTS } from "#/api/queryKeys";

/** The key is of leads, because each change of a lead or of a task makes the numbers old. */
export const dashboardQuery = queryOptions({
	queryKey: [...LEADS, "dashboard"],
	queryFn: async ({ signal }) => (await crmDashboard({ signal })).items[0] ?? null,
});

export const deliveryDashboardQuery = queryOptions({
	queryKey: [...PROJECTS, "dashboard"],
	queryFn: async ({ signal }) => (await deliveryDashboard({ signal })).items[0] ?? null,
});
