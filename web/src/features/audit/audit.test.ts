import { readFileSync } from "node:fs";
import { expect, test } from "vitest";
import { auditFilters, isWrongRecord, toParams } from "#/features/audit/auditFilters";
import { type Change, fieldsOf, groupsOf, recordOf } from "#/features/audit/changes";
import { TABLES, tableOf } from "#/features/audit/tables";
import { valueText } from "#/features/audit/values";

const EWA = "0198c0de-0000-7000-8000-00000000000a";
const people = new Map([[EWA, "Ewa Lis"]]);

const change = (id: number, table: string, more: Partial<Change> = {}): Change => ({
	id,
	table,
	rowId: EWA,
	recordName: null,
	actorName: "Ewa Lis",
	changedAt: "2026-12-30T12:00:00Z",
	source: null,
	before: { name: "a" },
	after: { name: "b" },
	...more,
});

// A new column has a history by itself, and this test asks for its name.
test("each followed column has a name for people", () => {
	const followed = JSON.parse(readFileSync("../db/followed-columns.json", "utf8"));
	const named = Object.entries(TABLES).map(([table, { columns }]) => [
		table,
		Object.keys(columns).sort(),
	]);
	expect(Object.fromEntries(named)).toEqual(followed);
});

test("what is new in the database is shown under its own name", () => {
	expect(tableOf("crm.plans").name).toBe("crm.plans");
	expect(fieldsOf(change(1, "crm.leads", { before: {}, after: { colour: "red" } }))).toEqual([
		"colour",
	]);
});

test.each([
	["auth.users", "is_active", false, "No"],
	["crm.leads", "stage", "won", "Won"],
	["crm.leads", "stage", "frozen", "frozen"],
	["crm.leads", "owner_id", EWA, "Ewa Lis"],
	["crm.leads", "owner_id", "0198c0de-0000-7000-8000-0000deadbeef", "…deadbeef"],
	["crm.offers", "valid_until", "2026-12-30", "30 Dec 2026"],
	["billing.invoices", "gross", 1234.5, "1,234.50"],
	["auth.user_roles", "role", "sales_manager", "Sales manager"],
	["marketing.requests", "channel", "linkedin", "LinkedIn"],
	["crm.plans", "steps", ["a"], '["a"]'],
	["crm.companies", "phone", "2026-12", "2026-12"],
])("a value of %s.%s is readable", (table, column, value, text) => {
	expect(valueText(table, column, value, people)).toBe(text);
});

test("a record without a name has the end of its id, and an account the name of the person", () => {
	expect(recordOf(change(1, "crm.leads", { recordName: "Oak" }), people)).toBe("Oak");
	expect(recordOf(change(1, "crm.leads"), people)).toBe("…0000000a");
	expect(recordOf(change(1, "auth.user_roles"), people)).toBe("Ewa Lis");
});

test("an operation is grouped by the table and the record", () => {
	const groups = groupsOf([
		change(1, "crm.leads"),
		change(2, "crm.companies"),
		change(3, "crm.leads"),
	]);
	expect(groups.map(({ table, changes }) => [table, changes.map(({ id }) => id)])).toEqual([
		["crm.leads", [1, 3]],
		["crm.companies", [2]],
	]);
});

test("a wrong address shows the list without that filter, but never half of an id as everything", () => {
	expect(auditFilters.parse({ person: "x", table: "auth.sessions", kind: "x", from: "x" })).toEqual(
		{},
	);
	expect(isWrongRecord({ record: "0198" })).toBe(true);
	expect(isWrongRecord({ record: EWA })).toBe(false);
	expect(isWrongRecord({})).toBe(false);
});

test("the last day of a period is in it", () => {
	const { changedAtFrom, changedAtTo, tableSchema, tableName } = toParams({
		from: "2026-12-30",
		to: "2026-12-30",
		table: "crm.leads",
	});
	expect(Date.parse(changedAtTo ?? "") - Date.parse(changedAtFrom ?? "")).toBe(24 * 3_600_000);
	expect([tableSchema, tableName]).toEqual(["crm", "leads"]);
});
