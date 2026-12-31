import { queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import { createApiKey, listApiKeys, revokeApiKey } from "#/api/generated/gateway/endpoints";
import type { CreateApiKeyRequest } from "#/api/generated/gateway/models";

export const apiKeysQuery = queryOptions({
	queryKey: ["api-keys"],
	queryFn: ({ signal }) => listApiKeys({ signal }),
});

/** Also after a refusal: it often means that the list is out of date. */
function useRefresh() {
	const queryClient = useQueryClient();
	return () => queryClient.invalidateQueries({ queryKey: apiKeysQuery.queryKey });
}

export type NewKey = { name: string; key: string };

/** The key goes straight to the page. As a result of the mutation it would stay in the cache. */
export function useCreateApiKey(onCreated: (key: NewKey) => void) {
	return useMutation({
		mutationFn: async (data: CreateApiKeyRequest) => {
			const { key } = await createApiKey(data);
			onCreated({ name: data.name, key });
		},
		onSettled: useRefresh(),
	});
}

export function useRevokeApiKey() {
	return useMutation({
		mutationFn: (id: string) => revokeApiKey(id),
		onSettled: useRefresh(),
	});
}
