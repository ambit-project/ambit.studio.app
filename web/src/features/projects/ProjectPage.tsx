import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { ApiError } from "#/api/ApiError";
import type { DeliveryProjectsRow } from "#/api/generated/delivery/models";
import { DataState } from "#/components/data/DataState";
import { DetailRow } from "#/components/data/DetailRow";
import { dayKey } from "#/components/data/dates";
import { Page } from "#/components/layout/Page";
import { Section } from "#/components/layout/Section";
import { dayText } from "#/components/moments/days";
import { buttonVariants } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { EndDay } from "#/features/projects/EndDay";
import { ChangeProjectDialog } from "#/features/projects/forms/ProjectDialogs";
import { ProjectHistory } from "#/features/projects/history/ProjectHistory";
import { ProjectMark } from "#/features/projects/ProjectMark";
import { projectQuery } from "#/features/projects/projectQueries";
import { ProjectCharges } from "#/features/projects/services/ProjectCharges";
import { ProjectServices } from "#/features/projects/services/ProjectServices";
import { isClosed } from "#/features/projects/statuses";
import { ProjectActions } from "#/features/projects/steps/ProjectActions";
import { ProjectStatuses } from "#/features/projects/steps/ProjectStatuses";
import { useProjectSteps } from "#/features/projects/steps/useProjectSteps";

export function ProjectPage({ id }: { id: string }) {
	const project = useQuery(projectQuery(id));
	const { data } = project;
	const steps = useProjectSteps(data);
	const canManage = useCan("projects.manage");
	// An address cut in half is not an identifier, which is a different refusal of the API.
	if (project.error instanceof ApiError && [400, 404].includes(project.error.status)) {
		return <NoProject />;
	}
	return (
		<Page
			title={data?.name ?? "Project"}
			beside={data && <ProjectMark status={data.status} />}
			actions={
				data && (
					<div className="flex flex-wrap gap-2">
						<ProjectHistory project={data} />
						{canManage && !isClosed(data.status) && (
							<>
								<ChangeProjectDialog project={data} />
								<ProjectActions project={data} busy={steps.busy} onStep={steps.take} />
							</>
						)}
					</div>
				)
			}
			card
		>
			{steps.message}
			<DataState query={project}>
				{(loaded) => (
					<div className="grid items-start gap-4 lg:grid-cols-[17.5rem_1fr]">
						<Details project={loaded} />
						<div className="grid min-w-0 gap-4">
							<ProjectServices project={loaded} />
							<ProjectCharges projectId={loaded.id} />
							<ProjectStatuses projectId={loaded.id} />
						</div>
					</div>
				)}
			</DataState>
			{steps.windows}
		</Page>
	);
}

function Details({ project }: { project: DeliveryProjectsRow }) {
	const seesCompanies = useCan("crm.view");
	return (
		<Section title="Details">
			<dl className="grid gap-2">
				<DetailRow name="Code">
					<span className="font-mono text-xs">{project.code}</span>
				</DetailRow>
				<DetailRow name="Client">
					{seesCompanies ? (
						<Link
							to="/companies/$companyId"
							// A client has the same identifier in both services.
							params={{ companyId: project.clientId }}
							className="font-medium text-foreground underline-offset-4 hover:underline"
						>
							{project.clientName}
						</Link>
					) : (
						project.clientName
					)}
				</DetailRow>
				<DetailRow name="Leader">{project.managerName}</DetailRow>
				<DetailRow name="Starts">
					{project.startsOn && <time dateTime={project.startsOn}>{dayText(project.startsOn)}</time>}
				</DetailRow>
				<DetailRow name="Ends">{project.endsOn && <EndDay project={project} />}</DetailRow>
				<DetailRow name="Added">
					<time dateTime={project.createdAt}>{dayText(dayKey(project.createdAt))}</time>
				</DetailRow>
			</dl>
		</Section>
	);
}

function NoProject() {
	return (
		<Page title="There is no such project" card>
			<Link
				to="/projects"
				className={buttonVariants({ variant: "outline", className: "justify-self-start" })}
			>
				Go to projects
			</Link>
		</Page>
	);
}
