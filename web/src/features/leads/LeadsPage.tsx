import { useQuery } from "@tanstack/react-query";
import { Columns3, List, X } from "lucide-react";
import { salesPeopleQuery } from "#/api/peopleQueries";
import { DataState } from "#/components/data/DataState";
import { monthAndYear } from "#/components/data/months";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { EmptyList } from "#/components/lists/EmptyList";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { Paging } from "#/components/lists/Paging";
import { SearchField } from "#/components/lists/SearchField";
import { ViewSwitch } from "#/components/lists/ViewSwitch";
import { Button } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { LeadBoard } from "#/features/leads/board/LeadBoard";
import { NewLeadDialog } from "#/features/leads/forms/LeadDialogs";
import type { LeadFilters } from "#/features/leads/leadFilters";
import { leadsQuery, leadsTotal, useLeadOwner } from "#/features/leads/leadQueries";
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
	const owners = useQuery({ ...salesPeopleQuery, enabled: seesAll }).data ?? [];
	const owner = useLeadOwner(filters.owner);
	const isList = filters.view === "list";
	return (
		<Page
			title="Leads"
			description="What may become a sale, from the first talk to an answer."
			actions={canManage && <NewLeadDialog />}
			wide={!isList}
		>
			<div className="flex flex-wrap items-center gap-x-4 gap-y-3">
				<search className="flex flex-wrap items-center gap-x-4 gap-y-3 max-sm:w-full">
					<SearchField
						label="Title or company"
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
					{isList && (filters.closed || filters.currency) && (
						<Button
							variant="outline"
							onClick={() => onFilter({ closed: undefined, currency: undefined })}
						>
							<span className="sr-only">Remove the filter: </span>
							{[filters.closed && `Closed in ${monthAndYear(filters.closed)}`, filters.currency]
								.filter(Boolean)
								.join(", ")}
							<X aria-hidden />
						</Button>
					)}
				</search>
				<ViewSwitch
					views={[
						{ name: "Board", icon: Columns3, value: undefined },
						{ name: "List", icon: List, value: "list" as const },
					]}
					value={filters.view}
					onChange={(view) => onFilter({ view })}
				/>
			</div>
			{steps.message}
			{isList ? (
				<LeadsList filters={filters} onFilter={onFilter} />
			) : (
				<LeadBoard
					filters={{ ...filters, owner }}
					steps={steps}
					onShowAll={(stage) => onFilter({ view: "list", stage })}
				/>
			)}
			{steps.windows}
		</Page>
	);
}

function LeadsList({ filters, onFilter }: Props) {
	const asked = { ...filters, owner: useLeadOwner(filters.owner) };
	const leads = useQuery(leadsQuery(asked));
	return (
		<DataState
			query={leads}
			isEmpty={({ items }) => items.length === 0}
			empty={
				<EmptyList
					page={filters.page}
					filtered={Boolean(
						filters.search || filters.owner || filters.stage || filters.closed || filters.currency,
					)}
					noMatch="No leads match these filters."
					nothing="There are no leads yet."
					onFirstPage={() => onFilter({ page: undefined })}
					onClear={() =>
						onFilter({
							search: undefined,
							owner: undefined,
							stage: undefined,
							closed: undefined,
							currency: undefined,
						})
					}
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
						total={leadsTotal(asked)}
						onPage={(page) => onFilter({ page })}
					/>
				</>
			)}
		</DataState>
	);
}
