import { z } from "zod";

export const CURRENCIES = ["PLN", "EUR", "USD"] as const;

/** The address of the report. What is wrong in it is left out, because people send links to each other. */
export const reportFilters = z.object({
	/** Without it there is the present year. */
	year: z.int().min(2000).max(2100).optional().catch(undefined),
	/** Without it there are zlotys. */
	currency: z.enum(["EUR", "USD"]).optional().catch(undefined),
});

export type ReportFilters = z.infer<typeof reportFilters>;
