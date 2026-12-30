import { CornerUpRight, type LucideIcon, Phone, SquareCheck, Users } from "lucide-react";

/** As in crm.activity_check. */
export const KINDS: Record<string, { name: string; icon: LucideIcon }> = {
	task: { name: "Task", icon: SquareCheck },
	call: { name: "Call", icon: Phone },
	meeting: { name: "Meeting", icon: Users },
	follow_up: { name: "Follow-up", icon: CornerUpRight },
};

export const kindOf = (kind: string) => KINDS[kind] ?? { name: kind, icon: SquareCheck };
