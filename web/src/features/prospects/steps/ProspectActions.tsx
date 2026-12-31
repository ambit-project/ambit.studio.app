import {
	Building2,
	CircleX,
	Hand,
	Link2,
	type LucideIcon,
	Pencil,
	RotateCcw,
	Undo2,
	UserRound,
} from "lucide-react";
import type { PresalesProspectsRow } from "#/api/generated/presales/models";
import { Button } from "#/components/ui/button";
import { type Step, stepsOf, type Viewer } from "#/features/prospects/prospects";

type Props = {
	prospect: PresalesProspectsRow;
	viewer: Viewer;
	busy: boolean;
	onStep: (step: Step) => void;
};

const BUTTONS: Record<Step, { name: string; icon: LucideIcon; main?: true }> = {
	change: { name: "Change", icon: Pencil },
	assign: { name: "Assign", icon: UserRound },
	release: { name: "Release", icon: Undo2 },
	reject: { name: "Reject", icon: CircleX },
	attach: { name: "Link to a company", icon: Link2 },
	restore: { name: "Restore", icon: RotateCcw, main: true },
	take: { name: "Take", icon: Hand, main: true },
	convert: { name: "Add to companies", icon: Building2, main: true },
};

/** Only what this person can do with the prospect now. */
export function ProspectActions({ prospect, viewer, busy, onStep }: Props) {
	return stepsOf(prospect, viewer).map((step) => {
		const { name, icon: Icon, main } = BUTTONS[step];
		return (
			<Button
				key={step}
				variant={main ? "default" : "outline"}
				disabled={busy}
				focusableWhenDisabled
				onClick={() => onStep(step)}
			>
				<Icon aria-hidden />
				{name}
			</Button>
		);
	});
}
