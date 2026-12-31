import { useQuery } from "@tanstack/react-query";
import { X } from "lucide-react";
import { projectPeopleQuery } from "#/api/peopleQueries";
import { DataState } from "#/components/data/DataState";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { EmptyList } from "#/components/lists/EmptyList";
import { FilterSelect } from "#/components/lists/FilterSelect";
import { Paging } from "#/components/lists/Paging";
import { SearchField } from "#/components/lists/SearchField";
import { Button } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { NewProjectDialog } from "#/features/projects/forms/ProjectDialogs";
import { ProjectCards, ProjectTable } from "#/features/projects/list/ProjectList";
import { isFiltered, type ProjectFilters } from "#/features/projects/projectFilters";
import { clientQuery, projectsQuery, projectsTotal } from "#/features/projects/projectQueries";
import { STATUSES } from "#/features/projects/statuses";

type Props = {
	filters: ProjectFilters;
	/** Changes only what it gets, and goes back to the first page unless it gets a page. */
	onFilter: (change: ProjectFilters) => void;
};

const NO_FILTERS = {
	search: undefined,
	status: undefined,
	manager: undefined,
	client: undefined,
};

const STATUS_OPTIONS = [
	{ value: "open", name: "Open" },
	...Object.entries(STATUSES).map(([value, { name }]) => ({ value, name })),
];

export function ProjectsPage({ filters, onFilter }: Props) {
	const projects = useQuery(projectsQuery(filters));
	const people = useQuery(projectPeopleQuery).data ?? [];
	const canManage = useCan("projects.manage");
	return (
		<Page
			title="Projects"
			description="What was sold and has to be done."
			actions={canManage && <NewProjectDialog />}
		>
			<search className="flex flex-wrap items-center gap-x-4 gap-y-3">
				<SearchField
					label="Code, name or client"
					maxLength={100}
					value={filters.search}
					onSearch={(search) => onFilter({ search })}
				/>
				<FilterSelect
					label="Status"
					value={filters.status}
					options={STATUS_OPTIONS}
					onChange={(status) => onFilter({ status: status as ProjectFilters["status"] })}
				/>
				<FilterSelect
					label="Leader"
					value={filters.manager}
					options={people}
					onChange={(manager) => onFilter({ manager })}
				/>
				{filters.client && (
					<ClientFilter id={filters.client} onClear={() => onFilter({ client: undefined })} />
				)}
			</search>
			<DataState
				query={projects}
				isEmpty={({ items }) => items.length === 0}
				empty={
					<EmptyList
						page={filters.page}
						filtered={isFiltered(filters)}
						noMatch="No projects match these filters."
						nothing="There are no projects yet."
						onFirstPage={() => onFilter({ page: undefined })}
						onClear={() => onFilter(NO_FILTERS)}
					/>
				}
			>
				{({ items, hasMore }) => (
					<>
						<Panel busy={projects.isPlaceholderData}>
							<ProjectTable projects={items} filters={filters} onSort={onFilter} />
							<ProjectCards projects={items} />
						</Panel>
						<Paging
							page={filters.page}
							rows={items.length}
							hasMore={hasMore}
							total={projectsTotal(filters)}
							onPage={(page) => onFilter({ page })}
						/>
					</>
				)}
			</DataState>
		</Page>
	);
}

/** Chosen on the list of clients. Here it can only be taken off. */
function ClientFilter({ id, onClear }: { id: string; onClear: () => void }) {
	const client = useQuery(clientQuery(id));
	const name = client.data?.name ?? (client.error ? "Unknown client" : "…");
	return (
		<Button
			variant="outline"
			aria-label={`Projects of all clients, not only ${name}`}
			onClick={onClear}
		>
			{name}
			<X aria-hidden />
		</Button>
	);
}
