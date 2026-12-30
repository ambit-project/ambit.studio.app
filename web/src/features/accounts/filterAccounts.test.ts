import { expect, test } from "vitest";
import type { AccountResponse } from "#/api/generated/gateway/models";
import { filterAccounts } from "#/features/accounts/filterAccounts";

const account = (name: string, login: string, isActive = true) =>
	({ name, login, isActive }) as AccountResponse;

const ACCOUNTS = [account("Żaneta Nowak", "zaneta"), account("Jan Kowalski", "jk", false)];
const names = (filters: Parameters<typeof filterAccounts>[1]) =>
	filterAccounts(ACCOUNTS, filters).map(({ name }) => name);

test("without filters everybody is on the list", () => {
	expect(names({})).toHaveLength(2);
});

test.each([" żan", "ZANETA", "nowak"])("%j finds a person by name or login", (search) => {
	expect(names({ search })).toEqual(["Żaneta Nowak"]);
});

test("the status narrows the search", () => {
	expect(names({ status: "blocked" })).toEqual(["Jan Kowalski"]);
	expect(names({ status: "active", search: "jan" })).toEqual([]);
});
