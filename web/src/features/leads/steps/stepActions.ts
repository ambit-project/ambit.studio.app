import { ArrowRight, CircleCheck, CircleX } from "lucide-react";
import type { CrmLeadsRow } from "#/api/generated/crm/models";
import type { Action } from "#/components/layout/ActionsMenu";
import type { Step } from "#/features/leads/leadQueries";
import { OPEN_STAGES, STAGES } from "#/features/leads/stages";

/** Where an open lead can go, for its menu. */
export const stepActions = ({ stage }: CrmLeadsRow, onStep: (step: Step) => void): Action[] => [
	...OPEN_STAGES.filter((other) => other !== stage).map((other) => ({
		name: `Move to ${STAGES[other].name}`,
		icon: ArrowRight,
		onChoose: () => onStep(other),
	})),
	{ name: "Won", icon: CircleCheck, onChoose: () => onStep("won") },
	{ name: "Lost", icon: CircleX, onChoose: () => onStep("lost") },
];
