import { z } from "zod";

export const DAYS = [14, 60, 365] as const;

export type Days = (typeof DAYS)[number];

/** The address of the renewals. Without it there are the next 60 days. */
export const renewalFilters = z.object({
	days: z.literal([14, 365]).optional().catch(undefined),
});
