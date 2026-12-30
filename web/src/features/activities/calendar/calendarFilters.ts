import { z } from "zod";

/** The address of the calendar. What is wrong in it is left out, because people send links to each other. */
export const calendarFilters = z.object({
	/** Without it there is a month. */
	view: z.literal("week").optional().catch(undefined),
	/** Any day of the period. Without it there is today. */
	day: z.iso.date().optional().catch(undefined),
	person: z.guid().optional().catch(undefined),
});

export type CalendarFilters = z.infer<typeof calendarFilters>;
