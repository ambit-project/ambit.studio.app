import { queryOptions, useMutation, useQueryClient, useSuspenseQuery } from "@tanstack/react-query";
import { changePassword, me, signIn, signOut } from "#/api/generated/gateway/endpoints";
import type { ChangePasswordRequest, SignInRequest } from "#/api/generated/gateway/models";
import type { Permission } from "#/features/auth/permissions";
import { ME_KEY } from "#/features/auth/session";

export const meQuery = queryOptions({
	queryKey: ME_KEY,
	queryFn: ({ signal }) => me({ signal }),
	staleTime: 60_000,
});

/** The signed-in person. Only for screens behind the sign-in check, which has already loaded it. */
export function useMe() {
	return useSuspenseQuery(meQuery).data;
}

/** Only hides what would be refused anyway: the database decides. */
export function useCan(permission: Permission | undefined) {
	const { permissions } = useMe();
	return !permission || permissions.includes(permission);
}

export function useSignIn() {
	const queryClient = useQueryClient();
	return useMutation({
		mutationFn: (data: SignInRequest) => signIn(data),
		onSuccess: () => queryClient.clear(),
	});
}

export function useChangePassword() {
	const queryClient = useQueryClient();
	return useMutation({
		mutationFn: (data: ChangePasswordRequest) => changePassword(data),
		// The next page asks again. This one keeps its texts until then.
		onSuccess: () => queryClient.invalidateQueries({ queryKey: ME_KEY, refetchType: "none" }),
	});
}

export function useSignOut() {
	return useMutation({
		mutationFn: () => signOut(),
		// Loading the page anew leaves nothing of this person in memory.
		onSuccess: () => window.location.replace("/sign-in"),
	});
}
