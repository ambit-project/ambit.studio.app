import { ArrowRight } from "lucide-react";
import { dayAndTime } from "#/components/data/dates";
import { None } from "#/components/data/None";
import {
	type ChangeKind,
	type ChangeRow,
	type Columns,
	kindOfChange,
	type Line,
	linesOf,
	textOf,
} from "#/components/history/changes";

/** A value of a column as people read it. */
export type Show = (column: string, value: unknown) => string;

type Props = { row: ChangeRow; columns: Columns; show: Show };

/** One change: who and when, and each field before and after. */
export function ChangeEntry({ row, columns, show }: Props) {
	const kind = kindOfChange(row);
	return (
		<div className="grid gap-1.5">
			<p className="flex flex-wrap items-baseline gap-x-2">
				<span className="font-medium">{row.actorName ?? "Unknown"}</span>
				{row.source === "agent" && <span className="text-muted-foreground">through an agent</span>}
				{kind === "added" && <span>added it</span>}
				{kind === "removed" && <span className="font-medium text-danger-strong">removed it</span>}
				<time dateTime={row.changedAt} className="font-mono text-xs text-muted-foreground">
					{dayAndTime(row.changedAt)}
				</time>
			</p>
			<ChangeLines row={row} columns={columns} show={show} />
		</div>
	);
}

/** Only the fields. What was removed shows the last values. */
export function ChangeLines({ row, columns, show }: Props) {
	const kind = kindOfChange(row);
	return (
		<dl className="grid gap-1">
			{linesOf(row, columns).map((line) => (
				<ChangeLine key={line.column} line={line} kind={kind} show={show} />
			))}
		</dl>
	);
}

type LineProps = { line: Line; kind: ChangeKind; show: Show };

function ChangeLine({ line: { column, name, before, after }, kind, show }: LineProps) {
	const text = (value: unknown) => textOf(value, (some) => show(column, some)) ?? <None />;
	return (
		<div className="grid grid-cols-[6.5rem_1fr] gap-x-2">
			<dt className="wrap-anywhere text-muted-foreground">{name}</dt>
			<dd className="min-w-0 wrap-anywhere">
				{kind !== "added" && <span className="text-muted-foreground">{text(before)}</span>}
				{kind === "changed" && (
					<ArrowRight
						className="mx-1.5 inline size-3.5 text-muted-foreground"
						role="img"
						aria-label="to"
					/>
				)}
				{kind !== "removed" && text(after)}
			</dd>
		</div>
	);
}
