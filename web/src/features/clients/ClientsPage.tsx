import { useQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { EmptyList } from "#/components/lists/EmptyList";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { Paging } from "#/components/lists/Paging";
import { SearchField } from "#/components/lists/SearchField";
import { ClientCards, ClientTable } from "#/features/clients/ClientList";
import type { ClientFilters } from "#/features/clients/clientFilters";
import { clientsQuery, clientsTotal } from "#/features/clients/clientQueries";

type Props = {
	filters: ClientFilters;
	/** Changes only what it gets, and goes back to the first page unless it gets a page. */
	onFilter: (change: ClientFilters) => void;
};

const PROJECTS = [
	{ value: "some", name: "With projects" },
	{ value: "none", name: "Without a project" },
];

export function ClientsPage({ filters, onFilter }: Props) {
	const clients = useQuery(clientsQuery(filters));
	return (
		<Page title="Clients" description="Companies that have bought something." narrow>
			<search className="flex flex-wrap items-center gap-x-4 gap-y-3">
				<SearchField
					label="Name of the client"
					maxLength={100}
					value={filters.search}
					onSearch={(search) => onFilter({ search })}
				/>
				<FilterSelect
					label="Projects"
					value={filters.projects}
					options={PROJECTS}
					onChange={(projects) => onFilter({ projects: projects as ClientFilters["projects"] })}
				/>
			</search>
			<DataState
				query={clients}
				isEmpty={({ items }) => items.length === 0}
				empty={
					<EmptyList
						page={filters.page}
						filtered={Boolean(filters.search || filters.projects)}
						noMatch="No clients match these filters."
						nothing="There are no clients yet. A company becomes one with its first won lead."
						onFirstPage={() => onFilter({ page: undefined })}
						onClear={() => onFilter({ search: undefined, projects: undefined })}
					/>
				}
			>
				{({ items, hasMore }) => (
					<>
						<Panel busy={clients.isPlaceholderData}>
							<ClientTable clients={items} filters={filters} onSort={onFilter} />
							<ClientCards clients={items} />
						</Panel>
						<Paging
							page={filters.page}
							rows={items.length}
							hasMore={hasMore}
							total={clientsTotal(filters)}
							onPage={(page) => onFilter({ page })}
						/>
					</>
				)}
			</DataState>
		</Page>
	);
}
