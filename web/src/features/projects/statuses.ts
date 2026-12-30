/** As in delivery.projects. */
export const STATUSES = {
	planned: { name: "Planned", tone: "info" },
	active: { name: "Active", tone: "success" },
	on_hold: { name: "On hold", tone: "warning" },
	done: { name: "Done", tone: "neutral" },
	cancelled: { name: "Cancelled", tone: "neutral" },
} as const;

export type Status = keyof typeof STATUSES;

/** The API describes a status only as a text. */
export const statusOf = (code: string) => STATUSES[code as Status];

export const isClosed = (code: string) => code === "done" || code === "cancelled";
