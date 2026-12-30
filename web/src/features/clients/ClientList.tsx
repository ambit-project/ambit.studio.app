import { Link } from "@tanstack/react-router";
import type { DeliveryClientsRow } from "#/api/generated/delivery/models";
import { StatusMark } from "#/components/data/StatusMark";
import { Table } from "#/components/data/Table";
import { useCan } from "#/features/auth/authQueries";
import { type ClientFilters, sortChange, sortedBy } from "#/features/clients/clientFilters";

type Props = { clients: DeliveryClientsRow[] };

type TableProps = Props & { filters: ClientFilters; onSort: (change: ClientFilters) => void };

const LINK = "text-primary underline-offset-4 hover:underline max-md:py-1.5";

export function ClientTable({ clients, filters, onSort }: TableProps) {
	const sort = (column: Parameters<typeof sortedBy>[1]) => ({
		sorted: sortedBy(filters, column),
		onSort: () => onSort(sortChange(filters, column)),
	});
	return (
		<Table
			label="Clients"
			head={[
				{ name: "Name", sort: sort("name") },
				"Status",
				{ name: "Projects", sort: sort("projectsCount") },
			]}
		>
			{clients.map((client) => (
				<tr key={client.id}>
					<td className="wrap-anywhere">
						<ClientName client={client} />
					</td>
					<td>
						<ClientMark isActive={client.isActive} />
					</td>
					<td>
						<ProjectsLink client={client} />
					</td>
				</tr>
			))}
		</Table>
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
		<Link to="/companies/$companyId" params={{ companyId: id }} className={`${LINK} font-semibold`}>
			{name}
		</Link>
	) : (
		<span className="font-semibold">{name}</span>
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
