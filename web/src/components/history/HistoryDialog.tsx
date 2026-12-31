import { Dialog } from "@base-ui/react/dialog";
import { useInfiniteQuery } from "@tanstack/react-query";
import { ArrowRight, History } from "lucide-react";
import { DataState } from "#/components/data/DataState";
import { dayAndTime } from "#/components/data/dates";
import { None } from "#/components/data/None";
import { DialogBody, DialogHeader } from "#/components/forms/FormDialog";
import { type Columns, isAdded, type Line, linesOf, textOf } from "#/components/history/changes";
import type { historyOptions } from "#/components/history/historyOptions";
import { Button } from "#/components/ui/button";

type Props = {
	/** What it is the history of. */
	name: string;
	query: ReturnType<typeof historyOptions>;
	columns: Columns;
	/** A value of a column as people read it. */
	show: (column: string, value: unknown) => string;
};

/** Who changed what, from which value to which. */
export function HistoryDialog(props: Props) {
	return (
		<Dialog.Root>
			<Dialog.Trigger render={<Button variant="outline" />}>
				<History aria-hidden />
				History
			</Dialog.Trigger>
			<Dialog.Portal>
				<Dialog.Backdrop className="fixed inset-0 z-20 bg-overlay" />
				<Dialog.Popup className="fixed top-1/2 left-1/2 z-20 flex max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-160 -translate-1/2 flex-col rounded-xl border bg-popover shadow-dialog outline-none">
					<DialogHeader title={`History of ${props.name}`} />
					<Changes {...props} />
				</Dialog.Popup>
			</Dialog.Portal>
		</Dialog.Root>
	);
}

/** Asked only when the window is open. */
function Changes({ query, columns, show }: Props) {
	const changes = useInfiniteQuery(query);
	return (
		<DialogBody>
			<DataState
				query={changes}
				isEmpty={({ pages }) => pages[0]?.items.length === 0}
				empty={<p>Nothing has changed yet.</p>}
			>
				{({ pages }) => (
					<ol aria-label="Changes" className="grid">
						{pages
							.flatMap(({ items }) => items)
							.map((row) => (
								<li
									key={row.id}
									className="grid gap-1.5 border-b py-3 first:pt-0 last:border-b-0 last:pb-0"
								>
									<p className="flex flex-wrap items-baseline gap-x-2">
										<span className="font-medium">{row.actorName}</span>
										{isAdded(row) && <span>added it</span>}
										<time
											dateTime={row.changedAt}
											className="font-mono text-xs text-muted-foreground"
										>
											{dayAndTime(row.changedAt)}
										</time>
									</p>
									<dl className="grid gap-1">
										{linesOf(row, columns).map((line) => (
											<ChangeLine key={line.column} line={line} added={isAdded(row)} show={show} />
										))}
									</dl>
								</li>
							))}
					</ol>
				)}
			</DataState>
			{changes.hasNextPage && (
				<Button
					variant="outline"
					className="justify-self-start"
					disabled={changes.isFetchingNextPage}
					focusableWhenDisabled
					onClick={() => changes.fetchNextPage()}
				>
					Show older changes
				</Button>
			)}
		</DialogBody>
	);
}

type LineProps = { line: Line; added: boolean; show: Props["show"] };

function ChangeLine({ line: { column, name, before, after }, added, show }: LineProps) {
	const text = (value: unknown) => textOf(value, (some) => show(column, some)) ?? <None />;
	return (
		<div className="grid grid-cols-[6.5rem_1fr] gap-x-2">
			<dt className="text-muted-foreground">{name}</dt>
			<dd className="min-w-0 wrap-anywhere">
				{!added && (
					<>
						<span className="text-muted-foreground">{text(before)}</span>
						<ArrowRight
							className="mx-1.5 inline size-3.5 text-muted-foreground"
							role="img"
							aria-label="to"
						/>
					</>
				)}
				{text(after)}
			</dd>
		</div>
	);
}
