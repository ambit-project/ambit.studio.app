import { useCan, useMe } from "#/features/auth/authQueries";
import type { Viewer } from "#/features/prospects/prospects";

export const useViewer = (): Viewer => ({
	id: useMe().id,
	takes: useCan("prospects.take"),
	helpsAll: useCan("leads.all"),
});
