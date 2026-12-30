import { keepPreviousData, queryOptions } from "@tanstack/react-query";
import { crmSalesByMonth } from "#/api/generated/crm/endpoints";
import type { CrmSalesByMonthRow } from "#/api/generated/crm/models";
import { LEADS } from "#/api/queryKeys";

type Filled<Row> = { [Name in keyof Row]: NonNullable<Row[Name]> };

/** Only the percentage may be missing: nothing can be compared with a month without sales. */
export type SalesMonth = Filled<Omit<CrmSalesByMonthRow, "changePercent">> &
	Pick<CrmSalesByMonthRow, "changePercent">;

export const salesQuery = (year: number, currency: string) =>
	queryOptions({
		// A won lead changes the report.
		queryKey: [...LEADS, "sales", year, currency],
		// A function of the database cannot promise that a column is never empty.
		queryFn: async ({ signal }) =>
			(await crmSalesByMonth({ year, currency }, { signal })).items as SalesMonth[],
		placeholderData: keepPreviousData,
	});
