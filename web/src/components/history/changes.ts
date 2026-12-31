/** One row of a history, as in audit.change_log. */
export type ChangeRow = {
	id: number;
	/** Only the columns that changed. Empty when the record was added. */
	before: unknown;
	after: unknown;
	actorName: string | null;
	changedAt: string;
	/** `agent` when an agent did it on behalf of the person. */
	source: string | null;
};

/** Names of the columns for people, in the order in which they are shown. */
export type Columns = Record<string, string>;

type Values = Record<string, unknown>;

export type Line = { column: string; name: string; before: unknown; after: unknown };

const isEmpty = (value: unknown) => value === null || value === undefined || value === "";

/** What changed, line by line. A column that has just appeared in the database is shown under its own name. */
export function linesOf(row: ChangeRow, columns: Columns): Line[] {
	const before = (row.before ?? {}) as Values;
	const after = (row.after ?? {}) as Values;
	const changed = new Set([...Object.keys(before), ...Object.keys(after)]);
	const known = Object.keys(columns).filter((column) => changed.has(column));
	const unknown = [...changed].filter((column) => !(column in columns));
	return [...known, ...unknown]
		.map((column) => ({
			column,
			name: columns[column] ?? column,
			before: before[column],
			after: after[column],
		}))
		.filter((line) => !isEmpty(line.before) || !isEmpty(line.after));
}

const hasNone = (values: unknown) => Object.keys((values ?? {}) as Values).length === 0;

/** As in audit_app.changes. */
export type ChangeKind = "added" | "changed" | "removed";

export const kindOfChange = ({ before, after }: Pick<ChangeRow, "before" | "after">): ChangeKind =>
	hasNone(before) ? "added" : hasNone(after) ? "removed" : "changed";

/** Text of a value, or nothing when it is empty. */
export const textOf = (value: unknown, show: (value: unknown) => string) =>
	isEmpty(value) ? undefined : show(value);
