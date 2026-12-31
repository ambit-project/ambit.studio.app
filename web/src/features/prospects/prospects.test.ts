import { expect, test } from "vitest";
import { STATUSES, type Status, stepsOf, type Viewer } from "#/features/prospects/prospects";

const LENA: Viewer = { id: "lena", takes: false, helpsAll: false };
const ANNA: Viewer = { id: "anna", takes: true, helpsAll: false };
const PIOTR = { ...ANNA, id: "piotr" };
const EWA: Viewer = { id: "ewa", takes: true, helpsAll: true };

/** For each status of a prospect that Lena added and Anna took. */
const stepsFor = (viewer: Viewer) =>
	Object.fromEntries(
		(Object.keys(STATUSES) as Status[]).map((status) => [
			status,
			stepsOf({ status, createdBy: "lena", takerId: status === "new" ? null : "anna" }, viewer),
		]),
	);

test("pre-sales only corrects what nobody has taken", () => {
	expect(stepsFor(LENA)).toEqual({ new: ["change"], taken: [], converted: [], rejected: [] });
	expect(stepsFor({ ...LENA, id: "olek" }).new).toEqual([]);
});

test("who has taken it decides, and others wait", () => {
	expect(stepsFor(ANNA)).toEqual({
		new: ["reject", "take"],
		taken: ["change", "release", "reject", "attach", "convert"],
		converted: [],
		rejected: ["restore"],
	});
	expect(stepsFor(PIOTR).taken).toEqual([]);
});

test("a manager gives it to people and helps with what is taken", () => {
	expect(stepsFor(EWA)).toEqual({
		new: ["assign", "reject", "take"],
		taken: ["assign", "release", "reject", "attach", "convert"],
		converted: [],
		rejected: ["restore"],
	});
});
