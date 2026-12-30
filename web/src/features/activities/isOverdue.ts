import type { Activity } from "#/features/activities/activityQueries";

export const isOverdue = ({ startsAt, doneAt }: Pick<Activity, "startsAt" | "doneAt">) =>
	!doneAt && new Date(startsAt) < new Date();
