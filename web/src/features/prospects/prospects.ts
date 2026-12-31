import type { PresalesProspectsRow } from "#/api/generated/presales/models";

/** The codes are the same as in crm.prospects. */
export const STATUSES = {
	new: { name: "New", tone: "info" },
	taken: { name: "Taken", tone: "warning" },
	converted: { name: "In the CRM", tone: "success" },
	rejected: { name: "Rejected", tone: "neutral" },
} as const;

export type Status = keyof typeof STATUSES;

export const TEMPERATURES = {
	hot: { name: "Hot", tone: "warning" },
	cold: { name: "Cold", tone: "info" },
} as const;

export type Temperature = keyof typeof TEMPERATURES;

export const TEMPERATURE_OPTIONS = Object.entries(TEMPERATURES).map(([value, { name }]) => ({
	value,
	name,
}));

/** The API describes these codes only as texts. */
export const statusOf = (code: string) => STATUSES[code as Status];
export const temperatureOf = (code: string) => TEMPERATURES[code as Temperature];

/** The person who looks, with what they may do. */
export type Viewer = { id: string; takes: boolean; helpsAll: boolean };

export type Step =
	"change" | "assign" | "release" | "reject" | "attach" | "restore" | "take" | "convert";

type Subject = Pick<PresalesProspectsRow, "status" | "createdBy" | "takerId">;

/** The buttons for this person now. The database decides anyway, so this only hides what it would refuse. */
export function stepsOf({ status, createdBy, takerId }: Subject, viewer: Viewer): Step[] {
	const isNew = status === "new";
	const isTaken = status === "taken";
	const handles = viewer.takes && isTaken && (takerId === viewer.id || viewer.helpsAll);
	const steps: Record<Step, boolean> = {
		change: (isNew && createdBy === viewer.id) || (isTaken && takerId === viewer.id),
		assign: viewer.takes && viewer.helpsAll && (isNew || isTaken),
		release: handles,
		reject: handles || (viewer.takes && isNew),
		attach: handles,
		restore: viewer.takes && status === "rejected",
		take: viewer.takes && isNew,
		convert: handles,
	};
	return (Object.keys(steps) as Step[]).filter((step) => steps[step]);
}
