/** As in crm.leads. */
export const STAGES = {
	new: { name: "New", tone: "info" },
	contacted: { name: "Contacted", tone: "warning" },
	offer: { name: "Offer", tone: "warning" },
	won: { name: "Won", tone: "success" },
	lost: { name: "Lost", tone: "neutral" },
} as const;

export type Stage = keyof typeof STAGES;

export const OPEN_STAGES = ["new", "contacted", "offer"] as const;

/** The API describes a stage only as a text. */
export const stageOf = (code: string) => STAGES[code as Stage];
