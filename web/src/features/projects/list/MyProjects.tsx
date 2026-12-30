import { useInfiniteQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { Section } from "#/components/layout/Section";
import { Button } from "#/components/ui/button";
import { useMe } from "#/features/auth/authQueries";
import { EndDay } from "#/features/projects/EndDay";
import { ProjectLink } from "#/features/projects/list/ProjectList";
import { ProjectMark } from "#/features/projects/ProjectMark";
import { myProjectsQuery } from "#/features/projects/projectQueries";

/** Open projects that this person leads, for the home page. */
export function MyProjects() {
	const projects = useInfiniteQuery(myProjectsQuery(useMe().id));
	return (
		<Section title="My open projects">
			<DataState
				query={projects}
				isEmpty={({ pages }) => pages[0]?.items.length === 0}
				empty={<p>You lead no open projects.</p>}
			>
				{({ pages }) => (
					<ul aria-label="My open projects" className="grid">
						{pages
							.flatMap(({ items }) => items)
							.map((project) => (
								<li
									key={project.id}
									className="flex flex-wrap items-baseline gap-x-3 border-b py-2 first:pt-0 last:border-b-0 last:pb-0"
								>
									<ProjectLink project={project} />
									<span className="wrap-anywhere">{project.clientName}</span>
									<ProjectMark status={project.status} />
									<span className="sm:ml-auto">
										<span className="sr-only">Ends </span>
										<EndDay project={project} />
									</span>
								</li>
							))}
					</ul>
				)}
			</DataState>
			{projects.hasNextPage && (
				<Button
					variant="outline"
					className="justify-self-start"
					disabled={projects.isFetchingNextPage}
					focusableWhenDisabled
					onClick={() => projects.fetchNextPage()}
				>
					Show more
				</Button>
			)}
		</Section>
	);
}
