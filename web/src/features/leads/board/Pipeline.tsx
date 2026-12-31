import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { DataState } from "#/components/data/DataState";
import { Section } from "#/components/layout/Section";
import { pipelineQuery } from "#/features/leads/leadQueries";
import { STAGES } from "#/features/leads/stages";

/** Open leads by stage, for the home page. */
export function Pipeline() {
	const stages = useQuery(pipelineQuery);
	return (
		<Section title="Pipeline">
			<DataState
				query={stages}
				isEmpty={(rows) => rows.every(({ count }) => count === 0)}
				empty={<p>There are no open leads.</p>}
			>
				{(rows) => {
					const highest = Math.max(...rows.map(({ count }) => count));
					return (
						<ul aria-label="Open leads by stage" className="grid gap-1">
							{rows.map(({ stage, count }) => (
								<li key={stage}>
									<Link
										to="/leads"
										search={{ view: "list", stage }}
										className="-mx-2 grid gap-1.5 rounded-md px-2 py-2 hover:bg-accent"
									>
										<span className="flex justify-between">
											{STAGES[stage].name}
											<span className="font-medium tabular-nums">{count}</span>
										</span>
										<span className="h-2 rounded-sm bg-neutral-soft" aria-hidden>
											<span
												className="block h-full rounded-sm bg-chart"
												style={{ width: `${(count / highest) * 100}%` }}
											/>
										</span>
									</Link>
								</li>
							))}
						</ul>
					);
				}}
			</DataState>
		</Section>
	);
}
