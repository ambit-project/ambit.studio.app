import { expect, test } from "vitest";
import type { Viewer } from "#/features/marketing/requests";
import {
	canAddLinks,
	canChangeFiles,
	canDeleteLink,
	siteOf,
	sizeText,
} from "#/features/marketing/results/results";

const IGA: Viewer = { id: "iga", orders: false, decidesForAll: false, works: true };
const LEON = { ...IGA, id: "leon" };
const EWA = { id: "ewa", orders: true, decidesForAll: true, works: false };
const STATUSES = ["new", "in_progress", "in_review", "done", "cancelled"];

const statusesWhen = (allowed: (request: { status: string; assigneeId: string }) => boolean) =>
	STATUSES.filter((status) => allowed({ status, assigneeId: "iga" }));

test("files change only during the work, and links also when it is done", () => {
	expect(statusesWhen((request) => canChangeFiles(request, IGA))).toEqual(["in_progress"]);
	expect(statusesWhen((request) => canAddLinks(request, IGA))).toEqual(["in_progress", "done"]);
	for (const other of [LEON, EWA]) {
		expect(statusesWhen((request) => canChangeFiles(request, other))).toEqual([]);
		expect(statusesWhen((request) => canAddLinks(request, other))).toEqual([]);
	}
});

test("a link that was accepted stays", () => {
	const early = { addedAfterDone: false };
	const late = { addedAfterDone: true };
	expect(statusesWhen((request) => canDeleteLink(request, early, IGA))).toEqual(["in_progress"]);
	expect(statusesWhen((request) => canDeleteLink(request, late, IGA))).toContain("done");
	expect(statusesWhen((request) => canDeleteLink(request, late, LEON))).toEqual([]);
});

test.each([
	[5, "5 B"],
	[2048, "2 KB"],
	[1_023_000, "999 KB"],
	[1_048_000, "1.0 MB"],
	[10 * 1024 * 1024, "10.0 MB"],
])("%i bytes are %s", (bytes, text) => {
	expect(sizeText(bytes)).toBe(text);
});

test("a link shows its real site", () => {
	expect(siteOf("https://example.com:8080/bank.example?x=1")).toBe("example.com:8080");
	expect(siteOf("https://ex\u0430mple.com")).toMatch(/^xn--/);
	expect(siteOf("https://example.com:99999")).toBe("https://example.com:99999");
});
