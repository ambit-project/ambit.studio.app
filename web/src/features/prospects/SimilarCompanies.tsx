import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { DataState } from "#/components/data/DataState";
import { Section } from "#/components/layout/Section";
import { similarCompaniesQuery } from "#/features/prospects/prospectQueries";

/** So that sales does not add the same company twice. A hint only: the person decides. */
export function SimilarCompanies({ prospectId }: { prospectId: string }) {
	const similar = useQuery(similarCompaniesQuery(prospectId));
	return (
		<Section title="Similar companies in the CRM">
			<DataState
				query={similar}
				isEmpty={(companies) => companies.length === 0}
				empty={<p className="text-muted-foreground">None with a similar name or this website.</p>}
			>
				{(companies) => (
					<ul aria-label="Similar companies" className="grid gap-2">
						{companies.map(({ id, name, taxId }) => (
							<li key={id} className="flex flex-wrap items-baseline justify-between gap-x-3">
								<Link
									to="/companies/$companyId"
									params={{ companyId: id }}
									className="wrap-anywhere font-medium underline-offset-4 hover:underline"
								>
									{name}
								</Link>
								<span className="font-mono text-xs text-muted-foreground">{taxId}</span>
							</li>
						))}
					</ul>
				)}
			</DataState>
		</Section>
	);
}
