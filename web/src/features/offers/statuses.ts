import type { CrmOffersRow } from "#/api/generated/crm/models";

/** As in crm_app.offers. */
export const STATUSES = {
	draft: { name: "Draft", tone: "info" },
	approved: { name: "Approved", tone: "warning" },
	sending: { name: "Sending", tone: "info" },
	sent: { name: "Sent", tone: "warning" },
	expired: { name: "Out of date", tone: "danger" },
	won: { name: "Won", tone: "success" },
	lost: { name: "Lost", tone: "neutral" },
} as const;

export type Status = keyof typeof STATUSES;

export type Step = "approve" | "reopen" | "mark-sent" | "send" | "win" | "lose" | "delete";

type State = Pick<CrmOffersRow, "status" | "sentAt" | "leadStage" | "pdfStatus">;

/** What can be done next, the most likely one last. The database decides, and this only hides what it would refuse. */
export function stepsOf({ status, sentAt, leadStage, pdfStatus }: State): Step[] {
	const closed = leadStage === "won" || leadStage === "lost";
	switch (status as Status) {
		case "won":
		case "lost":
		// Until the mail server answers, nobody knows whether the client has it.
		case "sending":
			return [];
		case "draft":
			return closed ? [] : ["delete", "approve"];
		case "approved":
			if (closed) {
				return [];
			}
			return pdfStatus === "ready" ? ["reopen", "mark-sent", "send"] : ["reopen", "mark-sent"];
		case "expired":
			// The client may agree a day too late, but an old offer is not sent.
			return sentAt ? answers(closed) : closed ? [] : ["reopen"];
		case "sent":
			return answers(closed);
	}
}

const answers = (closed: boolean): Step[] => (closed ? ["lose"] : ["lose", "win"]);
