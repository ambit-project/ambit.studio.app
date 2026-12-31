import { expect, test } from "vitest";
import { STATUSES, type Status, stepsOf, type Viewer } from "#/features/marketing/requests";

const NOBODY: Viewer = { id: "", orders: false, decidesForAll: false, works: false };
const ANNA = { ...NOBODY, id: "anna", orders: true };
const PIOTR = { ...ANNA, id: "piotr" };
const EWA = { ...ANNA, id: "ewa", decidesForAll: true };
const IGA = { ...NOBODY, id: "iga", works: true };
const LEON = { ...IGA, id: "leon" };

/** For each status of a request that Anna ordered and Iga took. */
const stepsFor = (viewer: Viewer) =>
	Object.fromEntries(
		(Object.keys(STATUSES) as Status[]).map((status) => [
			status,
			stepsOf({ status, orderedBy: "anna", assigneeId: status === "new" ? null : "iga" }, viewer),
		]),
	);

const CLOSED = { done: [], cancelled: [] };

test("who ordered it and a manager decide", () => {
	const decisions = {
		new: ["cancel", "change"],
		in_progress: ["cancel"],
		in_review: ["cancel", "return", "accept"],
		...CLOSED,
	};
	expect(stepsFor(ANNA)).toEqual(decisions);
	expect(stepsFor(EWA)).toEqual(decisions);
});

test("another sales person only looks", () => {
	expect(Object.values(stepsFor(PIOTR)).flat()).toEqual([]);
});

test("marketing takes and submits, and only another person can take it over", () => {
	expect(stepsFor(IGA)).toEqual({
		new: ["take"],
		in_progress: ["submit"],
		in_review: [],
		...CLOSED,
	});
	expect(stepsFor(LEON)).toEqual({
		new: ["take"],
		in_progress: ["take"],
		in_review: [],
		...CLOSED,
	});
});
