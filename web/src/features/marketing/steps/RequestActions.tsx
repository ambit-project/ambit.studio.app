import { CircleCheck, CircleX, Hand, type LucideIcon, Pencil, Send, Undo2 } from "lucide-react";
import type { MarketingRequestsRow } from "#/api/generated/marketing/models";
import { Button } from "#/components/ui/button";
import { type Step, stepsOf, type Viewer } from "#/features/marketing/requests";

type Props = {
	request: MarketingRequestsRow;
	viewer: Viewer;
	busy: boolean;
	onStep: (step: Step) => void;
};

const BUTTONS: Record<Step, { name: string; icon: LucideIcon; main?: true }> = {
	cancel: { name: "Cancel request", icon: CircleX },
	change: { name: "Change", icon: Pencil },
	take: { name: "Take", icon: Hand, main: true },
	submit: { name: "Send for review", icon: Send, main: true },
	return: { name: "Return", icon: Undo2 },
	accept: { name: "Accept", icon: CircleCheck, main: true },
};

/** Only what this person can do with the request now. */
export function RequestActions({ request, viewer, busy, onStep }: Props) {
	return stepsOf(request, viewer).map((step) => {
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
				{step === "take" && request.assigneeId ? "Take over" : name}
			</Button>
		);
	});
}
