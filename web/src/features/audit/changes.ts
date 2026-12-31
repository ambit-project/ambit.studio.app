import type { AuditChangesRow, AuditOperationRow } from "#/api/generated/audit/models";
import { type ChangeRow, linesOf } from "#/components/history/changes";
import { tableOf } from "#/features/audit/tables";

/** One change of any table. */
export type Change = ChangeRow & {
	/** With its schema, e.g. crm.leads. */
	table: string;
	rowId: string;
	recordName: string | null;
};

/** Columns of a view and of a function may be empty as far as the API knows, but these never are. */
export const toChange = (row: AuditChangesRow | AuditOperationRow): Change => ({
	id: row.id ?? 0,
	before: row.before,
	after: row.after,
	actorName: row.actorName,
	changedAt: row.changedAt ?? "",
	// A whole operation has one source, which the change that was opened already shows.
	source: "source" in row ? row.source : null,
	table: `${row.tableSchema}.${row.tableName}`,
	rowId: row.rowId ?? "",
	recordName: row.recordName,
});

/** The end of it, because ids made at the same time begin the same way. */
export const shortId = (id: string) => `…${id.slice(-8)}`;

/** An entry has a name only when it was among what changed. The roles of a person have the id of that person. */
export const recordOf = (
	{ table, recordName, rowId }: Change,
	people: ReadonlyMap<string, string> | undefined,
) => recordName ?? (table.startsWith("auth.") ? people?.get(rowId) : undefined) ?? shortId(rowId);

export const fieldsOf = (change: Change) =>
	linesOf(change, tableOf(change.table).columns).map(({ name }) => name);

export type Group = { key: string; table: string; rowId: string; changes: Change[] };

/** By the table and the record, in the order in which they were first written. */
export function groupsOf(changes: Change[]): Group[] {
	const groups = new Map<string, Group>();
	for (const change of changes) {
		const { table, rowId } = change;
		const key = `${table} ${rowId}`;
		const group = groups.get(key) ?? { key, table, rowId, changes: [] };
		group.changes.push(change);
		groups.set(key, group);
	}
	return [...groups.values()];
}
