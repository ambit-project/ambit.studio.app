import { Link } from "@tanstack/react-router";
import type { DeliveryProjectsRow } from "#/api/generated/delivery/models";
import { None } from "#/components/data/None";
import { DataTable } from "#/components/lists/DataTable";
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
		<DataTable
			label="Projects"
			rows={projects}
			nameOf={({ name }) => name}
			addressOf={({ id }) => `/projects/${id}`}
			columns={[
				{
					name: "Name",
					sort: sort("name"),
					cellClass: "wrap-anywhere",
					cell: (project) => <ProjectLink project={project} />,
					text: ({ name }) => name,
				},
				{
					// Codes are given one after another, also after the thousandth, which a text would put too early.
					name: "Code",
					sort: sort("createdAt"),
					cellClass: "font-mono text-xs whitespace-nowrap",
					cell: ({ code }) => code,
					text: ({ code }) => code,
				},
				{
					name: "Client",
					sort: sort("clientName"),
					cellClass: "wrap-anywhere",
					cell: ({ clientName }) => clientName,
					text: ({ clientName }) => clientName,
				},
				{
					name: "Status",
					cell: ({ status }) => <ProjectMark status={status} />,
					text: ({ status }) => status,
				},
				{
					name: "Ends",
					sort: sort("endsOn"),
					cellClass: "whitespace-nowrap",
					cell: (project) => <EndDay project={project} />,
					text: ({ endsOn }) => endsOn,
				},
				{
					name: "Next renewal",
					className: WIDE,
					sort: sort("nextRenewalOn"),
					cellClass: "whitespace-nowrap",
					cell: ({ nextRenewalOn }) =>
						nextRenewalOn ? <DueDay day={nextRenewalOn} late="overdue" /> : <None />,
					text: ({ nextRenewalOn }) => nextRenewalOn,
				},
				{
					name: "Leader",
					className: WIDE,
					sort: sort("managerName"),
					cellClass: "whitespace-nowrap",
					cell: ({ managerName }) => managerName,
					text: ({ managerName }) => managerName,
				},
			]}
		/>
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
			className="font-medium text-foreground underline-offset-4 hover:underline max-md:py-1.5"
		>
			{name}
		</Link>
	);
}
