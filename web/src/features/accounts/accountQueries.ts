import { queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	blockAccount,
	changeAccount,
	createAccount,
	giveTemporaryPassword,
	listAccounts,
	unblockAccount,
} from "#/api/generated/gateway/endpoints";
import type {
	AccountResponse,
	ChangeAccountRequest,
	CreateAccountRequest,
} from "#/api/generated/gateway/models";
import { ME_KEY } from "#/features/auth/session";

export const accountsQuery = queryOptions({
	queryKey: ["accounts"],
	queryFn: ({ signal }) => listAccounts({ signal }),
});

/** Also after a refusal: it often means that the list is out of date. */
function useRefresh() {
	const queryClient = useQueryClient();
	return () =>
		Promise.all([
			queryClient.invalidateQueries({ queryKey: accountsQuery.queryKey }),
			// The change may be about the person who makes it.
			queryClient.invalidateQueries({ queryKey: ME_KEY }),
		]);
}

export function useCreateAccount() {
	return useMutation({
		mutationFn: (data: CreateAccountRequest) => createAccount(data),
		onSettled: useRefresh(),
	});
}

export function useChangeAccount(id: string) {
	return useMutation({
		mutationFn: (data: ChangeAccountRequest) => changeAccount(id, data),
		onSettled: useRefresh(),
	});
}

type Version = Pick<AccountResponse, "id" | "rowVersion">;

export function useBlockAccount() {
	return useMutation({
		mutationFn: ({ id, rowVersion }: Version) => blockAccount(id, { rowVersion }),
		onSettled: useRefresh(),
	});
}

export function useUnblockAccount() {
	return useMutation({
		mutationFn: ({ id, rowVersion }: Version) => unblockAccount(id, { rowVersion }),
		onSettled: useRefresh(),
	});
}

export function useGiveTemporaryPassword() {
	return useMutation({
		mutationFn: ({ id, rowVersion }: Version) => giveTemporaryPassword(id, { rowVersion }),
		onSettled: useRefresh(),
	});
}
