import { expect, test } from "vitest";
import { stepsOf } from "#/features/offers/statuses";

const OPEN = { leadStage: "offer", sentAt: null, pdfStatus: "ready" };
const SENT_AT = "2026-12-30T10:00:00Z";

test("an offer that is out of date is corrected before it is sent, and answered after", () => {
	expect(stepsOf({ ...OPEN, status: "expired" })).toEqual(["reopen"]);
	expect(stepsOf({ ...OPEN, status: "expired", sentAt: SENT_AT })).toEqual(["lose", "win"]);
});

test("when the lead is closed, what was sent can only be lost", () => {
	const closed = { ...OPEN, leadStage: "won" };
	expect(stepsOf({ ...closed, status: "draft" })).toEqual([]);
	expect(stepsOf({ ...closed, status: "approved" })).toEqual([]);
	expect(stepsOf({ ...closed, status: "sent", sentAt: SENT_AT })).toEqual(["lose"]);
});

test("a mail needs the PDF, and nothing changes until the mail server answers", () => {
	expect(stepsOf({ ...OPEN, status: "approved" })).toEqual(["reopen", "mark-sent", "send"]);
	expect(stepsOf({ ...OPEN, status: "approved", pdfStatus: "preparing" })).toEqual([
		"reopen",
		"mark-sent",
	]);
	expect(stepsOf({ ...OPEN, status: "sending" })).toEqual([]);
});
