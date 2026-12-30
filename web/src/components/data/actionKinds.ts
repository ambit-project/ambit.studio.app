import { type LucideIcon, Mail, Phone, Users } from "lucide-react";

export type ActionKind = "call" | "email" | "meeting";

/** What people in sales do, as in crm.action_add. */
export const ACTION_KINDS: Record<
	ActionKind,
	{ name: string; one: string; many: string; icon: LucideIcon; fill: string; ring: string }
> = {
	call: {
		name: "Call",
		one: "call",
		many: "calls",
		icon: Phone,
		fill: "bg-call",
		ring: "border-call",
	},
	email: {
		name: "E-mail",
		one: "e-mail",
		many: "e-mails",
		icon: Mail,
		fill: "bg-email",
		ring: "border-email",
	},
	meeting: {
		name: "Meeting",
		one: "meeting",
		many: "meetings",
		icon: Users,
		fill: "bg-meeting",
		ring: "border-meeting",
	},
};

export const ALL_KINDS = Object.keys(ACTION_KINDS) as ActionKind[];

/** The word that goes with a number. */
export const kindFor = (kind: ActionKind, count: number) =>
	count === 1 ? ACTION_KINDS[kind].one : ACTION_KINDS[kind].many;
