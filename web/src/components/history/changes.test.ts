import { expect, test } from "vitest";
import { kindOfChange, linesOf } from "#/components/history/changes";

const row = (before: object, after: object) => ({
	id: 1,
	before,
	after,
	actorName: "Ewa Lis",
	changedAt: "2026-12-30T12:00:00Z",
	source: null,
});

test("lines are in the order of the columns, and what is empty on both sides is left out", () => {
	const added = row({}, { phone: null, note: "x", name: "Oak" });
	expect(kindOfChange(added)).toBe("added");
	expect(linesOf(added, { name: "Name", phone: "Phone" }).map(({ name }) => name)).toEqual([
		"Name",
		"note",
	]);
	const cleared = row({ phone: "123" }, { phone: null });
	expect(kindOfChange(cleared)).toBe("changed");
	expect(linesOf(cleared, { phone: "Phone" })).toEqual([
		{ column: "phone", name: "Phone", before: "123", after: null },
	]);
});

test("what was removed has only the old values", () => {
	const removed = row({ name: "Oak" }, {});
	expect(kindOfChange(removed)).toBe("removed");
	expect(linesOf(removed, { name: "Name" })).toEqual([
		{ column: "name", name: "Name", before: "Oak", after: undefined },
	]);
});
