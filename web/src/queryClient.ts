import { MutationCache, QueryCache, QueryClient } from "@tanstack/react-query";
import { ApiError } from "#/api/ApiError";
import { leaveWhenSignedOut, ME_KEY } from "#/features/auth/session";

function onError(error: unknown) {
	leaveWhenSignedOut(error);
	// Somebody may have changed the roles in the meantime, and then the menu is out of date.
	if (error instanceof ApiError && error.status === 403) {
		queryClient.invalidateQueries({ queryKey: ME_KEY });
	}
}

export const queryClient: QueryClient = new QueryClient({
	queryCache: new QueryCache({
		// Asked before every page, which itself sends a stranger to sign-in.
		onError: (error, query) => query.queryKey[0] !== ME_KEY[0] && onError(error),
	}),
	mutationCache: new MutationCache({ onError }),
	defaultOptions: {
		queries: {
			// A refusal stays a refusal.
			retry: (failures, error) =>
				failures < 1 && !(error instanceof ApiError && error.status < 500),
		},
	},
});
