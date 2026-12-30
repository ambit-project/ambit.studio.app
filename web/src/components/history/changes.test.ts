import { readFileSync } from "node:fs";
import { expect, test } from "vitest";
import { isAdded, linesOf } from "#/components/history/changes";
import { COMPANY_COLUMNS } from "#/features/companies/history/companyColumns";
import { LEAD_COLUMNS } from "#/features/leads/history/leadColumns";
import { PROJECT_COLUMNS } from "#/features/projects/history/projectColumns";

const row = (before: object, after: object) => ({
	id: 1,
	before,
	after,
	actorName: "Ewa Lis",
	changedAt: "2026-12-30T12:00:00Z",
});

test("lines are in the order of the columns, and what is empty on both sides is left out", () => {
	const added = row({}, { phone: null, note: "x", name: "Oak" });
	expect(isAdded(added)).toBe(true);
	expect(linesOf(added, { name: "Name", phone: "Phone" }).map(({ name }) => name)).toEqual([
		"Name",
		"note",
	]);
	const cleared = row({ phone: "123" }, { phone: null });
	expect(isAdded(cleared)).toBe(false);
	expect(linesOf(cleared, { phone: "Phone" })).toEqual([
		{ column: "phone", name: "Phone", before: "123", after: null },
	]);
});

// A new column has a history by itself, and this test asks for its name.
test.each([
	["crm.companies", COMPANY_COLUMNS],
	["crm.leads", LEAD_COLUMNS],
	["delivery.projects", PROJECT_COLUMNS],
])("each followed column of %s has a name for people", (table, columns) => {
	const followed = JSON.parse(readFileSync("../db/followed-columns.json", "utf8"));
	expect(Object.keys(columns).sort()).toEqual(followed[table]);
});
