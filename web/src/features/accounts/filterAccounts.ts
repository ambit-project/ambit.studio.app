import type { AccountResponse } from "#/api/generated/gateway/models";

export type AccountFilters = { search?: string; status?: "active" | "blocked" };

/** A small company has a few dozen accounts, so the whole list is already here. */
export function filterAccounts(accounts: AccountResponse[], { search, status }: AccountFilters) {
	const text = search?.trim().toLowerCase() ?? "";
	return accounts.filter(
		({ name, login, isActive }) =>
			(!status || isActive === (status === "active")) &&
			(name.toLowerCase().includes(text) || login.toLowerCase().includes(text)),
	);
}
