import { type LucideIcon, Mail, Phone, Users } from "lucide-react";

export type ActionKind = "call" | "email" | "meeting";

/** What people in sales do, as in crm.action_add. */
export const ACTION_KINDS: Record<
	ActionKind,
	{ name: string; one: string; many: string; icon: LucideIcon }
> = {
	call: { name: "Call", one: "call", many: "calls", icon: Phone },
	email: { name: "E-mail", one: "e-mail", many: "e-mails", icon: Mail },
	meeting: { name: "Meeting", one: "meeting", many: "meetings", icon: Users },
};

export const ALL_KINDS = Object.keys(ACTION_KINDS) as ActionKind[];
