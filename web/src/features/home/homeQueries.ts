import { queryOptions } from "@tanstack/react-query";
import { billingDashboard } from "#/api/generated/billing/endpoints";
import { crmDashboard } from "#/api/generated/crm/endpoints";
import { deliveryDashboard } from "#/api/generated/delivery/endpoints";
import { BILLING, LEADS, PROJECTS } from "#/api/queryKeys";

/** The key is of leads, because each change of a lead or of a task makes the numbers old. */
export const dashboardQuery = queryOptions({
	queryKey: [...LEADS, "dashboard"],
	queryFn: async ({ signal }) => (await crmDashboard({ signal })).items[0] ?? null,
});

export const deliveryDashboardQuery = queryOptions({
	queryKey: [...PROJECTS, "dashboard"],
	queryFn: async ({ signal }) => (await deliveryDashboard({ signal })).items[0] ?? null,
});

/** One row for each currency that has anything. */
export const billingDashboardQuery = queryOptions({
	queryKey: [...BILLING, "dashboard"],
	queryFn: async ({ signal }) => (await billingDashboard({ signal })).items,
});
