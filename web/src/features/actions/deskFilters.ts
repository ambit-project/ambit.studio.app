import { z } from "zod";

/** The address of the desk of a sales person. What is wrong in it is left out. */
export const deskFilters = z.object({
	/** With which company somebody works now. Without it there is everything of all companies. */
	company: z.guid().optional().catch(undefined),
	/** Without it there are the leads. */
	tab: z.enum(["contacts", "actions", "notes"]).optional().catch(undefined),
	/** Whose leads. Only a manager sees those of others. */
	owner: z.guid().optional().catch(undefined),
	/** Without it there are the tasks of today. */
	tasks: z.literal("week").optional().catch(undefined),
});

export type DeskFilters = z.infer<typeof deskFilters>;
