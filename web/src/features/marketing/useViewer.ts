import { useCan, useMe } from "#/features/auth/authQueries";
import type { Viewer } from "#/features/marketing/requests";

export const useViewer = (): Viewer => ({
	id: useMe().id,
	orders: useCan("marketing.order"),
	decidesForAll: useCan("marketing.accept_all"),
	works: useCan("marketing.work"),
});
