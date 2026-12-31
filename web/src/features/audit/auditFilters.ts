import { z } from "zod";
import type { ChangeKind } from "#/components/history/changes";
import { addDays } from "#/components/moments/days";
import { TABLES } from "#/features/audit/tables";

export const KINDS = {
	added: { name: "Added", tone: "success" },
	changed: { name: "Changed", tone: "info" },
	removed: { name: "Removed", tone: "danger" },
} as const satisfies Record<ChangeKind, { name: string; tone: string }>;

const uuid = z.guid();

/** The address of the list. What is wrong in it is left out, because people send links to each other. */
export const auditFilters = z.object({
	person: uuid.optional().catch(undefined),
	table: z
		.enum(Object.keys(TABLES) as [string, ...string[]])
		.optional()
		.catch(undefined),
	kind: z.enum(["added", "changed", "removed"]).optional().catch(undefined),
	/** Days where the person who looks is, both included. */
	from: z.iso.date().optional().catch(undefined),
	to: z.iso.date().optional().catch(undefined),
	/** As typed, so half of an id is not silently a list of everything. */
	record: z.string().optional().catch(undefined),
	page: z.int().min(2).optional().catch(undefined),
});

export type AuditFilters = z.infer<typeof auditFilters>;

export const isFiltered = ({ person, table, kind, from, to, record }: AuditFilters) =>
	Boolean(person || table || kind || from || to || record);

export const isWrongRecord = ({ record }: AuditFilters) =>
	record !== undefined && !uuid.safeParse(record).success;

/** Midnight where the person is. */
const startOf = (day: string) => new Date(`${day}T00:00:00`).toISOString();

export function toParams({ person, table, kind, from, to, record }: AuditFilters) {
	const [tableSchema, tableName] = table?.split(".") ?? [];
	return {
		actorId: person,
		tableSchema,
		tableName,
		kind,
		rowId: record,
		changedAtFrom: from && startOf(from),
		changedAtTo: to && startOf(addDays(to, 1)),
	};
}
