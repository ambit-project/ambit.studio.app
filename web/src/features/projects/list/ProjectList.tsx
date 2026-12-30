import { Link } from "@tanstack/react-router";
import type { DeliveryProjectsRow } from "#/api/generated/delivery/models";
import { None } from "#/components/data/None";
import { Table } from "#/components/data/Table";
import { DueDay } from "#/features/projects/DueDay";
import { EndDay } from "#/features/projects/EndDay";
import { ProjectMark } from "#/features/projects/ProjectMark";
import { type ProjectFilters, sortChange, sortedBy } from "#/features/projects/projectFilters";

type Props = { projects: DeliveryProjectsRow[] };

type TableProps = Props & { filters: ProjectFilters; onSort: (change: ProjectFilters) => void };

/** Columns that are only on a wide screen. */
const WIDE = "max-xl:hidden";

export function ProjectTable({ projects, filters, onSort }: TableProps) {
	const sort = (column: Parameters<typeof sortedBy>[1]) => ({
		sorted: sortedBy(filters, column),
		onSort: () => onSort(sortChange(filters, column)),
	});
	return (
		<Table
			label="Projects"
			head={[
				// Codes are given one after another, also after the thousandth, which a text would put too early.
				{ name: "Code", sort: sort("createdAt") },
				{ name: "Name", sort: sort("name") },
				{ name: "Client", sort: sort("clientName") },
				"Status",
				{ name: "Ends", sort: sort("endsOn") },
				{ name: "Next renewal", className: WIDE, sort: sort("nextRenewalOn") },
				{ name: "Leader", className: WIDE, sort: sort("managerName") },
			]}
		>
			{projects.map((project) => (
				<tr key={project.id}>
					<td className="font-mono text-xs whitespace-nowrap">{project.code}</td>
					<td className="wrap-anywhere">
						<ProjectLink project={project} />
					</td>
					<td className="wrap-anywhere">{project.clientName}</td>
					<td>
						<ProjectMark status={project.status} />
					</td>
					<td className="whitespace-nowrap">
						<EndDay project={project} />
					</td>
					<td className={`${WIDE} whitespace-nowrap`}>
						{project.nextRenewalOn ? (
							<DueDay day={project.nextRenewalOn} late="overdue" />
						) : (
							<None />
						)}
					</td>
					<td className={`${WIDE} whitespace-nowrap`}>{project.managerName}</td>
				</tr>
			))}
		</Table>
	);
}

export function ProjectCards({ projects }: Props) {
	return (
		<ul aria-label="Projects" className="md:hidden">
			{projects.map((project) => (
				<li key={project.id} className="grid gap-0.5 border-b py-2.5 last:border-b-0">
					<ProjectLink project={project} />
					<span className="wrap-anywhere">{project.clientName}</span>
					<span className="flex flex-wrap justify-between gap-x-3">
						<ProjectMark status={project.status} />
						<span className="font-mono text-xs leading-5">{project.code}</span>
					</span>
					{project.nextRenewalOn && (
						<span className="flex flex-wrap gap-x-2">
							<span className="text-muted-foreground">Next renewal</span>
							<DueDay day={project.nextRenewalOn} late="overdue" />
						</span>
					)}
				</li>
			))}
		</ul>
	);
}

export function ProjectLink({ project: { id, name } }: { project: DeliveryProjectsRow }) {
	return (
		<Link
			to="/projects/$projectId"
			params={{ projectId: id }}
			className="font-semibold text-primary underline-offset-4 hover:underline max-md:py-1.5"
		>
			{name}
		</Link>
	);
}
