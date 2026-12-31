import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { DataState } from "#/components/data/DataState";
import { cents } from "#/components/data/numbers";
import { Section } from "#/components/layout/Section";
import { AccountLink } from "#/features/billing/account/AccountLink";
import { overdueOf } from "#/features/billing/receivables/ages";
import { receivablesQuery } from "#/features/billing/receivables/receivableQueries";

const SHOWN = 8;

/** Who should have paid already, for the home page. */
export function LateClients() {
	const receivables = useQuery(receivablesQuery());
	return (
		<Section
			title="Late with payment"
			action={
				<Link to="/receivables" className="text-foreground underline-offset-4 hover:underline">
					All receivables
				</Link>
			}
		>
			<DataState
				query={receivables}
				isEmpty={(rows) => !rows.some((row) => overdueOf(row) > 0)}
				empty={<p>Nobody is late.</p>}
			>
				{(rows) => (
					<ul aria-label="Late with payment" className="grid">
						{rows
							.filter((row) => overdueOf(row) > 0)
							.slice(0, SHOWN)
							.map((row) => (
								<li
									key={`${row.clientId} ${row.currencyCode}`}
									className="flex flex-wrap items-baseline justify-between gap-x-3 border-b py-2 first:pt-0 last:border-b-0 last:pb-0"
								>
									<AccountLink {...row} />
									<span className="font-mono text-xs">
										{cents(overdueOf(row))} {row.currencyCode}
									</span>
								</li>
							))}
					</ul>
				)}
			</DataState>
		</Section>
	);
}
