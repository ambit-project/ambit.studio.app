import { z } from "zod";

/** The address of the report of work. What is wrong in it is left out, because people send links to each other. */
export const activityFilters = z.object({
	/** Without it there is a week. */
	period: z.enum(["day", "month"]).optional().catch(undefined),
	/** Any day of the period. Without it there is today. */
	day: z.iso.date().optional().catch(undefined),
	/** Only for the list of actions. The numbers are always of everybody, to compare them. */
	person: z.guid().optional().catch(undefined),
	kind: z.enum(["call", "email", "meeting"]).optional().catch(undefined),
});

export type ActivityFilters = z.infer<typeof activityFilters>;
