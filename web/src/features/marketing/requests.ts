import type { MarketingRequestsRow } from "#/api/generated/marketing/models";
import type { Option } from "#/components/fields/SelectField";

/** The codes are the same as in marketing.requests. */
export const STATUSES = {
	new: { name: "New", tone: "info" },
	in_progress: { name: "In progress", tone: "success" },
	in_review: { name: "In review", tone: "warning" },
	done: { name: "Done", tone: "neutral" },
	cancelled: { name: "Cancelled", tone: "neutral" },
} as const;

export type Status = keyof typeof STATUSES;

export const KINDS = { social_post: "Post", campaign: "Campaign" } as const;

export type Kind = keyof typeof KINDS;

/** Only a post has one. */
export const CHANNELS = {
	linkedin: "LinkedIn",
	facebook: "Facebook",
	instagram: "Instagram",
	other: "Other",
} as const;

const optionsOf = (names: Record<string, string>): Option[] =>
	Object.entries(names).map(([value, name]) => ({ value, name }));

export const KIND_OPTIONS = optionsOf(KINDS);
export const CHANNEL_OPTIONS = optionsOf(CHANNELS);

/** The API describes these codes only as texts. */
export const statusOf = (code: string) => STATUSES[code as Status];
export const kindName = (code: string) => KINDS[code as Kind] ?? code;
export const channelName = (code: string) => CHANNELS[code as keyof typeof CHANNELS] ?? code;

/** The person who looks, with what they may do. */
export type Viewer = { id: string; orders: boolean; decidesForAll: boolean; works: boolean };

export type Step = "take" | "submit" | "accept" | "return" | "change" | "cancel";

type Subject = Pick<MarketingRequestsRow, "status" | "orderedBy" | "assigneeId">;

/** The buttons for this person now. The database decides anyway, so this only hides what it would refuse. */
export function stepsOf({ status, orderedBy, assigneeId }: Subject, viewer: Viewer): Step[] {
	const decides = viewer.orders && (viewer.decidesForAll || orderedBy === viewer.id);
	const mine = assigneeId === viewer.id;
	const steps: Record<Step, boolean> = {
		cancel: decides && ["new", "in_progress", "in_review"].includes(status),
		change: decides && status === "new",
		take: viewer.works && (status === "new" || (status === "in_progress" && !mine)),
		submit: viewer.works && status === "in_progress" && mine,
		return: decides && status === "in_review",
		accept: decides && status === "in_review",
	};
	return (Object.keys(steps) as Step[]).filter((step) => steps[step]);
}
