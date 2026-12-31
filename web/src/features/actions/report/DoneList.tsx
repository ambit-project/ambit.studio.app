import { useInfiniteQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { cn } from "cn";
import { Trash2 } from "lucide-react";
import { type ReactNode, type Ref, useRef, useState } from "react";
import type { CrmSalesActionsRow } from "#/api/generated/crm/models";
import { ACTION_KINDS, type ActionKind } from "#/components/data/actionKinds";
import { DataState } from "#/components/data/DataState";
import { dayInPoland, timeInPoland } from "#/components/data/dates";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { Section } from "#/components/layout/Section";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { Button } from "#/components/ui/button";
import { dayName, type Period } from "#/features/actions/report/periods";
import { doneQuery, useDeleteAction } from "#/features/actions/report/reportQueries";

type Props = {
	ref: Ref<HTMLDivElement>;
	period: Period;
	/** Without it there are actions of everybody. */
	person: string | undefined;
	kind: ActionKind | undefined;
	/** Next to the heading. */
	filters: ReactNode;
};

/** What is behind the numbers, day by day, the latest first. */
export function DoneList({ ref, period, person, kind, filters }: Props) {
	const actions = useInfiniteQuery(doneQuery(period, person, kind));
	const remove = useDeleteAction();
	const [chosen, setChosen] = useState<CrmSalesActionsRow>();
	const list = useRef<HTMLDivElement>(null);
	return (
		<div ref={ref} className="scroll-mt-4">
			<Section title="Actions" action={filters}>
				{remove.error && <ErrorAlert error={remove.error} />}
				<div ref={list} tabIndex={-1} className="outline-none">
					<DataState
						query={actions}
						isEmpty={({ pages }) => pages[0]?.items.length === 0}
						empty={<p>Nothing was logged.</p>}
					>
						{({ pages }) => (
							<div className={cn("grid gap-4", actions.isPlaceholderData && "opacity-60")}>
								{byDay(pages.flatMap(({ items }) => items)).map(([day, items]) => (
									<section key={day} aria-label={dayName(day)}>
										<h3 className="text-sm text-muted-foreground">{dayName(day)}</h3>
										<ul>
											{items.map((action) => (
												<Done
													key={action.id}
													action={action}
													onDelete={() => {
														remove.reset();
														setChosen(action);
													}}
												/>
											))}
										</ul>
									</section>
								))}
							</div>
						)}
					</DataState>
				</div>
				{actions.hasNextPage && (
					<Button
						variant="outline"
						className="justify-self-start"
						disabled={actions.isFetchingNextPage}
						focusableWhenDisabled
						onClick={() => actions.fetchNextPage()}
					>
						Show older
					</Button>
				)}
			</Section>
			<ConfirmDialog
				open={chosen !== undefined}
				title={chosen ? `Delete this ${ACTION_KINDS[chosen.kind as ActionKind].one}?` : ""}
				keep="Keep"
				confirm="Delete"
				onKeep={() => setChosen(undefined)}
				onConfirm={() => {
					setChosen(undefined);
					if (chosen) {
						// The button goes away together with the row.
						remove.mutate(chosen.id, { onSuccess: () => list.current?.focus() });
					}
				}}
			>
				{chosen?.companyName}: it will no longer count as work of {chosen?.userName}. It cannot be
				undone.
			</ConfirmDialog>
		</div>
	);
}

const LINK = "font-medium text-foreground underline-offset-4 hover:underline";

function Done({ action, onDelete }: { action: CrmSalesActionsRow; onDelete: () => void }) {
	const { happenedAt, userName, companyId, companyName, leadId, leadTitle, comment } = action;
	const { one, icon: Icon, ring } = ACTION_KINDS[action.kind as ActionKind];
	const time = timeInPoland(happenedAt);
	return (
		<li className="flex min-h-11 items-start gap-3 border-b py-2 last:border-b-0">
			<time dateTime={happenedAt} className="font-mono text-xs leading-7 text-muted-foreground">
				{time}
			</time>
			<span className={cn("grid size-7 shrink-0 place-items-center rounded-full border-2", ring)}>
				<Icon className="size-3.5" aria-hidden />
			</span>
			<div className="min-w-0 flex-1 pt-0.5">
				<p className="wrap-anywhere">
					<strong>{userName}</strong> <span className="text-muted-foreground">{one},</span>{" "}
					<Link to="/companies/$companyId" params={{ companyId }} className={LINK}>
						{companyName}
					</Link>
					{leadId && (
						<>
							<span className="text-muted-foreground"> · </span>
							<Link
								to="/leads/$leadId"
								params={{ leadId }}
								className="underline-offset-4 hover:underline"
							>
								{leadTitle}
							</Link>
						</>
					)}
				</p>
				{comment && <p className="wrap-anywhere">{comment}</p>}
			</div>
			{action.canDelete && (
				<Button
					variant="ghost"
					size="icon-sm"
					className="max-md:size-10"
					aria-label={`Delete the ${one} of ${userName} at ${time}, ${companyName}`}
					onClick={onDelete}
				>
					<Trash2 aria-hidden />
				</Button>
			)}
		</li>
	);
}

/** They come in order, so each day is one piece. */
function byDay(actions: CrmSalesActionsRow[]) {
	const days = new Map<string, CrmSalesActionsRow[]>();
	for (const action of actions) {
		const day = dayInPoland(new Date(action.happenedAt));
		days.set(day, [...(days.get(day) ?? []), action]);
	}
	return [...days];
}
