import { useQuery } from "@tanstack/react-query";
import type { CrmLeadsRow } from "#/api/generated/crm/models";
import { DataState } from "#/components/data/DataState";
import { StepHistory } from "#/components/history/StepHistory";
import { Section } from "#/components/layout/Section";
import { Button } from "#/components/ui/button";
import { type Step, stageHistoryQuery } from "#/features/leads/leadQueries";
import { StageMark } from "#/features/leads/StageMark";
import { OPEN_STAGES, STAGES } from "#/features/leads/stages";

type Props = {
	lead: CrmLeadsRow;
	busy: boolean;
	/** Nothing for somebody who may only look. */
	onStep: ((step: Step) => void) | undefined;
};

/** Where the lead is now, and how it got there. */
export function LeadStages({ lead, busy, onStep }: Props) {
	const history = useQuery(stageHistoryQuery(lead.id));
	return (
		<Section title="Stages">
			{onStep && !lead.closedAt && (
				<fieldset className="grid grid-cols-3">
					<legend className="sr-only">Stage</legend>
					{OPEN_STAGES.map((stage) => (
						<Button
							key={stage}
							variant={stage === lead.stage ? "default" : "outline"}
							aria-pressed={stage === lead.stage}
							disabled={busy}
							focusableWhenDisabled
							className="rounded-none px-1 first-of-type:rounded-l-lg last-of-type:rounded-r-lg"
							onClick={() => stage !== lead.stage && onStep(stage)}
						>
							{STAGES[stage].name}
						</Button>
					))}
				</fieldset>
			)}
			<DataState query={history}>
				{({ items }) => (
					<StepHistory
						label="History of stages"
						steps={items.map(({ fromStage, toStage, ...step }) => ({
							...step,
							from: fromStage,
							to: toStage,
						}))}
						mark={(stage) => <StageMark stage={stage} />}
					/>
				)}
			</DataState>
		</Section>
	);
}
