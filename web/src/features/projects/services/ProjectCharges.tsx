import { useQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { dayKey } from "#/components/data/dates";
import { money } from "#/components/data/money";
import { Section } from "#/components/layout/Section";
import { dayText, periodText } from "#/components/moments/days";
import { chargesQuery } from "#/features/projects/services/serviceQueries";

/** What the client has to pay for in this project, the newest first. */
export function ProjectCharges({ projectId }: { projectId: string }) {
	const charges = useQuery(chargesQuery(projectId));
	return (
		<Section title="Charges">
			<DataState
				query={charges}
				isEmpty={({ items }) => items.length === 0}
				empty={<p>Nothing is charged yet. Finished work and each renewal will be here.</p>}
			>
				{({ items }) => (
					<ul aria-label="Charges" className="grid">
						{items.map((charge) => (
							<li
								key={charge.id}
								className="flex flex-wrap items-baseline gap-x-4 gap-y-0.5 border-b py-2 first:pt-0 last:border-b-0 last:pb-0"
							>
								<time
									dateTime={charge.createdAt}
									className="min-w-24 font-mono text-xs text-muted-foreground"
								>
									{dayText(dayKey(charge.createdAt))}
								</time>
								<span className="font-semibold wrap-anywhere">{charge.name}</span>
								{charge.periodFrom && charge.periodTo && (
									<span className="text-muted-foreground">
										{periodText(charge.periodFrom, charge.periodTo)}
									</span>
								)}
								<span className="ml-auto font-mono text-xs whitespace-nowrap">
									{money(charge.netPrice, charge.currencyCode)}
								</span>
							</li>
						))}
					</ul>
				)}
			</DataState>
		</Section>
	);
}
