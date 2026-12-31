import { queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	changeAvatar,
	createPersonalKey,
	endOtherSessions,
	endSession,
	removeAvatar,
	revokePersonalKey,
	showProfile,
} from "#/api/generated/gateway/endpoints";
import type { CreatePersonalKeyRequest } from "#/api/generated/gateway/models";
import { ME_KEY } from "#/features/auth/session";

export const profileQuery = (id: string) =>
	queryOptions({
		queryKey: ["profile", id],
		queryFn: ({ signal }) => showProfile(id, { signal }),
	});

function useRefresh(id: string) {
	const queryClient = useQueryClient();
	return () => queryClient.invalidateQueries({ queryKey: profileQuery(id).queryKey });
}

/** The picture is also in the menu and on the list of accounts. */
function useRefreshPictures(id: string) {
	const queryClient = useQueryClient();
	const refresh = useRefresh(id);
	return () =>
		Promise.all([
			refresh(),
			queryClient.invalidateQueries({ queryKey: ME_KEY }),
			queryClient.invalidateQueries({ queryKey: ["accounts"] }),
		]);
}

/** Only the own picture. */
export function useChangeAvatar(id: string) {
	return useMutation({
		mutationFn: (content: string) => changeAvatar({ content }),
		onSettled: useRefreshPictures(id),
	});
}

export function useRemoveAvatar(id: string) {
	return useMutation({
		mutationFn: () => removeAvatar(id),
		onSettled: useRefreshPictures(id),
	});
}

/** Without a session it ends all of them except the one of this browser. */
export function useEndSessions(id: string) {
	return useMutation({
		mutationFn: (sessionId: string | undefined) =>
			sessionId ? endSession(id, sessionId) : endOtherSessions(id),
		onSettled: useRefresh(id),
	});
}

export type NewKey = { name: string; key: string };

/** The key goes straight to the page. As a result of the mutation it would stay in the cache. */
export function useCreateKey(id: string, onCreated: (key: NewKey) => void) {
	return useMutation({
		mutationFn: async (data: CreatePersonalKeyRequest) => {
			const { key } = await createPersonalKey(data);
			onCreated({ name: data.name, key });
		},
		onSettled: useRefresh(id),
	});
}

export function useRevokeKey(id: string) {
	return useMutation({
		mutationFn: (keyId: string) => revokePersonalKey(id, keyId),
		onSettled: useRefresh(id),
	});
}
