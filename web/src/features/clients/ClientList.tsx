import { Link } from "@tanstack/react-router";
import type { DeliveryClientsRow } from "#/api/generated/delivery/models";
import { StatusMark } from "#/components/data/StatusMark";
import { DataTable } from "#/components/lists/DataTable";
import { Avatar } from "#/components/people/Avatar";
import { useCan } from "#/features/auth/authQueries";
import { type ClientFilters, sortChange, sortedBy } from "#/features/clients/clientFilters";

type Props = { clients: DeliveryClientsRow[] };

type TableProps = Props & { filters: ClientFilters; onSort: (change: ClientFilters) => void };

const LINK = "text-foreground underline-offset-4 hover:underline max-md:py-1.5";

export function ClientTable({ clients, filters, onSort }: TableProps) {
	const seesCompanies = useCan("crm.view");
	const sort = (column: Parameters<typeof sortedBy>[1]) => ({
		sorted: sortedBy(filters, column),
		onSort: () => onSort(sortChange(filters, column)),
	});
	return (
		<DataTable
			label="Clients"
			rows={clients}
			nameOf={({ name }) => name}
			addressOf={seesCompanies ? ({ id }) => `/companies/${id}` : undefined}
			columns={[
				{
					name: "Name",
					sort: sort("name"),
					cellClass: "wrap-anywhere",
					cell: (client) => (
						<span className="flex items-center gap-2.5">
							<Avatar name={client.name} size="small" square />
							<ClientName client={client} />
						</span>
					),
					text: ({ name }) => name,
				},
				{
					name: "Status",
					cell: ({ isActive }) => <ClientMark isActive={isActive} />,
					text: ({ isActive }) => (isActive ? "Active" : "Not active"),
				},
				{
					name: "Projects",
					sort: sort("projectsCount"),
					cell: (client) => <ProjectsLink client={client} />,
					text: ({ projectsCount }) => projectsCount ?? 0,
				},
			]}
		/>
	);
}

export function ClientCards({ clients }: Props) {
	return (
		<ul aria-label="Clients" className="md:hidden">
			{clients.map((client) => (
				<li
					key={client.id}
					className="grid justify-items-start gap-0.5 border-b py-2.5 last:border-b-0"
				>
					<ClientName client={client} />
					<ClientMark isActive={client.isActive} />
					<ProjectsLink client={client} />
				</li>
			))}
		</ul>
	);
}

/** Leads to the company for people who may look into the CRM. It has the same identifier there. */
function ClientName({ client: { id, name } }: { client: DeliveryClientsRow }) {
	const seesCompanies = useCan("crm.view");
	return seesCompanies ? (
		<Link to="/companies/$companyId" params={{ companyId: id }} className={`${LINK} font-medium`}>
			{name}
		</Link>
	) : (
		<span className="font-medium">{name}</span>
	);
}

/** Only an active client can have a new project. */
const ClientMark = ({ isActive }: { isActive: boolean }) => (
	<StatusMark tone={isActive ? "success" : "neutral"}>
		{isActive ? "Active" : "Not active"}
	</StatusMark>
);

function ProjectsLink({ client: { id, name, projectsCount } }: { client: DeliveryClientsRow }) {
	if (!projectsCount) {
		return <span className="text-muted-foreground">No projects</span>;
	}
	return (
		<Link to="/projects" search={{ client: id }} className={LINK}>
			{projectsCount === 1 ? "1 project" : `${projectsCount} projects`}
			<span className="sr-only"> of {name}</span>
		</Link>
	);
}
