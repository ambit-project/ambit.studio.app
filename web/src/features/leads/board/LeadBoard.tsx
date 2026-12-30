import { useQuery } from "@tanstack/react-query";
import { cn } from "cn";
import { type DragEvent, type ReactNode, useState } from "react";
import type { CrmLeadsRow } from "#/api/generated/crm/models";
import { DataState } from "#/components/data/DataState";
import type { Action } from "#/components/layout/ActionsMenu";
import { Button } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { LeadCard } from "#/features/leads/board/LeadCard";
import { sums } from "#/features/leads/board/sums";
import { type BoardFilters, columnQuery } from "#/features/leads/leadQueries";
import { OPEN_STAGES, STAGES, type Stage } from "#/features/leads/stages";
import type { useLeadSteps } from "#/features/leads/steps/useLeadSteps";

type Props = {
	filters: BoardFilters;
	/** What else can be done with a lead here. */
	moreActions?: (lead: CrmLeadsRow) => Action[];
	steps: ReturnType<typeof useLeadSteps>;
	/** The rest of a long column is on the list. */
	onShowAll: (stage: Stage) => void;
};

/** Open leads in their stages. Dragging is only a shortcut: the menu of a card does the same. */
export function LeadBoard({ filters, moreActions, steps, onShowAll }: Props) {
	const canManage = useCan("leads.manage");
	const [dragged, setDragged] = useState<CrmLeadsRow>();

	const [canClose, setCanClose] = useState(false);
	const drag = (lead: CrmLeadsRow | undefined) => {
		setDragged(lead);
		setCanClose(false);
		if (lead) {
			// Something new on the page at the very moment of the start would stop the dragging.
			setTimeout(() => setCanClose(true));
		}
	};

	const drop = (stage: Stage) => {
		drag(undefined);
		if (dragged) {
			steps.take(dragged, stage);
		}
	};

	return (
		<>
			<div className="grid items-start gap-4 md:grid-cols-3">
				{OPEN_STAGES.map((stage) => (
					<Column
						key={stage}
						stage={stage}
						filters={filters}
						canDrop={dragged !== undefined && dragged.stage !== stage}
						onDrop={() => drop(stage)}
						onShowAll={() => onShowAll(stage)}
					>
						{(lead) => (
							<LeadCard
								key={lead.id}
								lead={lead}
								busy={steps.moving === lead.id}
								moved={steps.moved === lead.id}
								onStep={canManage ? (step) => steps.take(lead, step) : undefined}
								moreActions={moreActions?.(lead)}
								onDrag={drag}
							/>
						)}
					</Column>
				))}
			</div>
			{dragged && canClose && (
				<div className="fixed inset-x-0 bottom-0 z-10 flex justify-center gap-4 border-t bg-card p-4 shadow-dialog">
					{(["won", "lost"] as const).map((stage) => (
						<DropPlace
							key={stage}
							canDrop
							onDrop={() => drop(stage)}
							className="grid h-14 w-60 place-items-center rounded-lg border-2 border-dashed border-line font-semibold"
						>
							{STAGES[stage].name}
						</DropPlace>
					))}
				</div>
			)}
		</>
	);
}

type ColumnProps = {
	stage: Stage;
	filters: BoardFilters;
	canDrop: boolean;
	onDrop: () => void;
	onShowAll: () => void;
	children: (lead: CrmLeadsRow) => ReactNode;
};

function Column({ stage, filters, canDrop, onDrop, onShowAll, children }: ColumnProps) {
	const leads = useQuery(columnQuery(filters, stage));
	const { items = [], hasMore = false } = leads.data ?? {};
	const { name } = STAGES[stage];
	return (
		<DropPlace canDrop={canDrop} onDrop={onDrop} className="min-w-0 rounded-lg border bg-muted">
			<section aria-label={name} aria-busy={leads.isPlaceholderData}>
				<header className="rounded-t-lg bg-table-head px-3 py-2 text-table-head-foreground">
					<h2 className="flex items-baseline justify-between text-sm">
						{name}
						<span className="font-mono text-xs font-normal">
							{items.length}
							{hasMore && "+"}
							<span className="sr-only"> leads</span>
						</span>
					</h2>
					{/* A sum of a part would only mislead. */}
					<p className="min-h-5 font-mono text-xs">{!hasMore && sums(items).join(" · ")}</p>
				</header>
				<div className="grid gap-2 p-2">
					<DataState query={leads} isEmpty={() => items.length === 0} empty={<p>No leads here.</p>}>
						{() => <ul className="grid gap-2">{items.map(children)}</ul>}
					</DataState>
					{hasMore && (
						<Button variant="outline" onClick={onShowAll}>
							Show all on the list
						</Button>
					)}
				</div>
			</section>
		</DropPlace>
	);
}

type DropPlaceProps = {
	canDrop: boolean;
	onDrop: () => void;
	className: string;
	children: ReactNode;
};

function DropPlace({ canDrop, onDrop, className, children }: DropPlaceProps) {
	const [over, setOver] = useState(false);
	const enter = (event: DragEvent) => {
		if (canDrop) {
			// Only this makes it a place where something can be dropped.
			event.preventDefault();
			setOver(true);
		}
	};
	return (
		// biome-ignore lint/a11y/noStaticElementInteractions: the menu of each card does the same without a mouse
		<div
			className={cn(className, over && canDrop && "bg-selected outline-2 outline-primary")}
			onDragOver={enter}
			onDragLeave={({ currentTarget, relatedTarget }) =>
				currentTarget.contains(relatedTarget as Node | null) || setOver(false)
			}
			onDrop={(event) => {
				event.preventDefault();
				setOver(false);
				onDrop();
			}}
		>
			{children}
		</div>
	);
}
