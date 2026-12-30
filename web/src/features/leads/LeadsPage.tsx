import { useQuery } from "@tanstack/react-query";
import { Columns3, List } from "lucide-react";
import { DataState } from "#/components/data/DataState";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { EmptyList } from "#/components/lists/EmptyList";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { Paging } from "#/components/lists/Paging";
import { SearchField } from "#/components/lists/SearchField";
import { Button } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { LeadBoard } from "#/features/leads/board/LeadBoard";
import { NewLeadDialog } from "#/features/leads/forms/LeadDialogs";
import type { LeadFilters } from "#/features/leads/leadFilters";
import { leadsQuery, leadsTotal, ownersQuery } from "#/features/leads/leadQueries";
import { LeadCards, LeadTable } from "#/features/leads/list/LeadList";
import { STAGES } from "#/features/leads/stages";
import { useLeadSteps } from "#/features/leads/steps/useLeadSteps";

type Props = {
	filters: LeadFilters;
	/** Changes only what it gets, and goes back to the first page unless it gets a page. */
	onFilter: (change: LeadFilters) => void;
};

const STAGE_OPTIONS = Object.entries(STAGES).map(([value, { name }]) => ({ value, name }));

export function LeadsPage({ filters, onFilter }: Props) {
	const steps = useLeadSteps();
	const canManage = useCan("leads.manage");
	const seesAll = useCan("leads.all");
	const owners = useQuery({ ...ownersQuery, enabled: seesAll }).data ?? [];
	const isList = filters.view === "list";
	return (
		<Page title="Leads" actions={canManage && <NewLeadDialog />}>
			<div className="flex flex-wrap items-center gap-x-4 gap-y-3">
				<search className="flex flex-wrap items-center gap-x-4 gap-y-3 max-sm:w-full">
					<SearchField
						label="Company"
						maxLength={100}
						value={filters.search}
						onSearch={(search) => onFilter({ search })}
					/>
					{seesAll && (
						<FilterSelect
							label="Owner"
							value={filters.owner}
							options={owners}
							onChange={(owner) => onFilter({ owner })}
						/>
					)}
					{isList && (
						<FilterSelect
							label="Stage"
							value={filters.stage}
							options={STAGE_OPTIONS}
							onChange={(stage) => onFilter({ stage: stage as LeadFilters["stage"] })}
						/>
					)}
				</search>
				<fieldset className="ml-auto flex">
					<legend className="sr-only">View</legend>
					<Button
						variant={isList ? "outline" : "default"}
						aria-pressed={!isList}
						className="rounded-r-none"
						onClick={() => onFilter({ view: undefined })}
					>
						<Columns3 aria-hidden />
						Board
					</Button>
					<Button
						variant={isList ? "default" : "outline"}
						aria-pressed={isList}
						className="rounded-l-none"
						onClick={() => onFilter({ view: "list" })}
					>
						<List aria-hidden />
						List
					</Button>
				</fieldset>
			</div>
			{steps.message}
			{isList ? (
				<LeadsList filters={filters} onFilter={onFilter} />
			) : (
				<LeadBoard
					filters={filters}
					steps={steps}
					onShowAll={(stage) => onFilter({ view: "list", stage })}
				/>
			)}
			{steps.windows}
		</Page>
	);
}

function LeadsList({ filters, onFilter }: Props) {
	const leads = useQuery(leadsQuery(filters));
	return (
		<DataState
			query={leads}
			isEmpty={({ items }) => items.length === 0}
			empty={
				<EmptyList
					page={filters.page}
					filtered={Boolean(filters.search || filters.owner || filters.stage)}
					noMatch="No leads match these filters."
					nothing="There are no leads yet."
					onFirstPage={() => onFilter({ page: undefined })}
					onClear={() => onFilter({ search: undefined, owner: undefined, stage: undefined })}
				/>
			}
		>
			{({ items, hasMore }) => (
				<>
					<Panel busy={leads.isPlaceholderData}>
						<LeadTable leads={items} filters={filters} onSort={onFilter} />
						<LeadCards leads={items} />
					</Panel>
					<Paging
						page={filters.page}
						rows={items.length}
						hasMore={hasMore}
						total={leadsTotal(filters)}
						onPage={(page) => onFilter({ page })}
					/>
				</>
			)}
		</DataState>
	);
}
