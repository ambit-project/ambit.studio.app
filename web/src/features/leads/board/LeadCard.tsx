import { Link } from "@tanstack/react-router";
import { cn } from "cn";
import { ArrowRight, CircleCheck, CircleX } from "lucide-react";
import { useEffect, useRef } from "react";
import type { CrmLeadsRow } from "#/api/generated/crm/models";
import { money } from "#/components/data/money";
import { type Action, ActionsMenu } from "#/components/layout/ActionsMenu";
import type { Step } from "#/features/leads/leadQueries";
import { NextStep } from "#/features/leads/NextStep";
import { OPEN_STAGES, STAGES } from "#/features/leads/stages";

type Props = {
	lead: CrmLeadsRow;
	busy: boolean;
	/** It has just come here from another column. */
	moved: boolean;
	/** Nothing for somebody who may only look. */
	onStep: ((step: Step) => void) | undefined;
	moreActions: Action[] | undefined;
	onDrag: (lead: CrmLeadsRow | undefined) => void;
};

export function LeadCard({ lead, busy, moved, onStep, moreActions = [], onDrag }: Props) {
	const card = useRef<HTMLLIElement>(null);
	// The menu that moved it is gone together with the card in the other column.
	useEffect(() => {
		if (moved) {
			card.current?.querySelector("button")?.focus();
		}
	}, [moved]);
	return (
		<li
			ref={card}
			draggable={onStep !== undefined}
			onDragStart={({ dataTransfer }) => {
				dataTransfer.effectAllowed = "move";
				dataTransfer.setData("text/plain", lead.title);
				onDrag(lead);
			}}
			onDragEnd={() => onDrag(undefined)}
			className={cn(
				"flex items-start gap-1 rounded-lg border bg-card p-2.5",
				onStep && "md:cursor-grab",
				busy && "opacity-60",
			)}
		>
			<div className="grid min-w-0 flex-1 gap-0.5">
				<Link
					to="/leads/$leadId"
					params={{ leadId: lead.id }}
					draggable={false}
					className="font-semibold wrap-anywhere text-primary underline-offset-4 hover:underline"
				>
					{lead.title}
				</Link>
				<span className="wrap-anywhere">{lead.companyName}</span>
				<span className="flex flex-wrap justify-between gap-x-3">
					<span className="font-mono text-xs leading-5">
						{money(lead.estimatedValue, lead.currencyCode)}
					</span>
					<NextStep lead={lead} />
				</span>
				<span className="text-xs text-muted-foreground">{lead.ownerName}</span>
			</div>
			{onStep && (
				<ActionsMenu
					label={`Actions for ${lead.title}, ${lead.companyName}`}
					actions={[
						...moreActions,
						...OPEN_STAGES.filter((stage) => stage !== lead.stage).map((stage) => ({
							name: `Move to ${STAGES[stage].name}`,
							icon: ArrowRight,
							onChoose: () => onStep(stage),
						})),
						{ name: "Won", icon: CircleCheck, onChoose: () => onStep("won") },
						{ name: "Lost", icon: CircleX, onChoose: () => onStep("lost") },
					]}
				/>
			)}
		</li>
	);
}
