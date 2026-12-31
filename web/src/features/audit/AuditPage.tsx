import { useQuery } from "@tanstack/react-query";
import { useState } from "react";
import { DataState } from "#/components/data/DataState";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { EmptyList } from "#/components/lists/EmptyList";
import { FilterDay } from "#/components/lists/FilterDay";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { Paging } from "#/components/lists/Paging";
import { SearchField } from "#/components/lists/SearchField";
import { type AuditFilters, isFiltered, isWrongRecord, KINDS } from "#/features/audit/auditFilters";
import { auditPeopleQuery, changesQuery, changesTotal } from "#/features/audit/auditQueries";
import { ChangeCards, ChangeTable } from "#/features/audit/ChangeList";
import { ChangeDialog, type Opened } from "#/features/audit/details/ChangeDialog";
import { TABLE_OPTIONS } from "#/features/audit/tables";

type Props = {
	filters: AuditFilters;
	/** Changes only what it gets, and goes back to the first page unless it gets a page. */
	onFilter: (change: AuditFilters) => void;
};

const NO_FILTERS: AuditFilters = {
	person: undefined,
	table: undefined,
	kind: undefined,
	from: undefined,
	to: undefined,
	record: undefined,
};

const KIND_OPTIONS = Object.entries(KINDS).map(([value, { name }]) => ({ value, name }));

export function AuditPage({ filters, onFilter }: Props) {
	const people = useQuery(auditPeopleQuery).data;
	const wrong = isWrongRecord(filters);
	const changes = useQuery({ ...changesQuery(filters), enabled: !wrong });
	// Kept here, because a new change may push the opened one off the page.
	const [opened, setOpened] = useState<Opened>();
	return (
		<Page title="Change history" description="Who changed what, in every part of the system.">
			<search className="flex flex-wrap items-center gap-x-4 gap-y-3">
				<FilterSelect
					label="Person"
					value={filters.person}
					options={[...(people ?? [])].map(([value, name]) => ({ value, name }))}
					onChange={(person) => onFilter({ person })}
				/>
				<FilterSelect
					label="What"
					value={filters.table}
					options={TABLE_OPTIONS}
					onChange={(table) => onFilter({ table })}
				/>
				<FilterSelect
					label="Change"
					value={filters.kind}
					options={KIND_OPTIONS}
					onChange={(kind) => onFilter({ kind: kind as AuditFilters["kind"] })}
				/>
				<FilterDay label="From" value={filters.from} onChange={(from) => onFilter({ from })} />
				<FilterDay label="To" value={filters.to} onChange={(to) => onFilter({ to })} />
				<SearchField
					label="Id of a record"
					maxLength={36}
					value={filters.record}
					onSearch={(record) => onFilter({ record })}
				/>
			</search>
			{wrong ? (
				<p role="status">This is not a whole id. Copy it from the details of a change.</p>
			) : (
				<DataState
					query={changes}
					isEmpty={({ items }) => items.length === 0}
					empty={
						<EmptyList
							page={filters.page}
							filtered={isFiltered(filters)}
							noMatch="No changes match these filters."
							nothing="Nothing has changed yet."
							onFirstPage={() => onFilter({ page: undefined })}
							onClear={() => onFilter(NO_FILTERS)}
						/>
					}
				>
					{({ items, hasMore }) => (
						<>
							<Panel busy={changes.isPlaceholderData}>
								<ChangeTable changes={items} people={people} onOpen={setOpened} />
								<ChangeCards changes={items} people={people} onOpen={setOpened} />
							</Panel>
							<Paging
								page={filters.page}
								rows={items.length}
								hasMore={hasMore}
								total={changesTotal(filters)}
								onPage={(page) => onFilter({ page })}
							/>
						</>
					)}
				</DataState>
			)}
			{opened && (
				<ChangeDialog opened={opened} people={people} onClose={() => setOpened(undefined)} />
			)}
		</Page>
	);
}
