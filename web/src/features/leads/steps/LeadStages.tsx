import { useQuery } from "@tanstack/react-query";
import { ArrowRight } from "lucide-react";
import type { CrmLeadsRow } from "#/api/generated/crm/models";
import { DataState } from "#/components/data/DataState";
import { dayAndTime } from "#/components/data/dates";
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
					<ol aria-label="History of stages" className="grid">
						{items.map((change) => (
							<li
								key={change.id}
								className="flex flex-wrap items-center gap-x-4 gap-y-0.5 border-b py-2 first:pt-0 last:border-b-0 last:pb-0"
							>
								<time
									dateTime={change.changedAt}
									className="font-mono text-xs text-muted-foreground"
								>
									{dayAndTime(change.changedAt)}
								</time>
								<span className="flex items-center gap-2 sm:min-w-56">
									{change.fromStage && (
										<>
											<StageMark stage={change.fromStage} />
											<ArrowRight className="size-3.5 text-muted-foreground" aria-label="to" />
										</>
									)}
									<StageMark stage={change.toStage} />
								</span>
								<span>{change.actorName}</span>
							</li>
						))}
					</ol>
				)}
			</DataState>
		</Section>
	);
}
