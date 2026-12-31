import { useInfiniteQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { DataState } from "#/components/data/DataState";
import { day } from "#/components/data/dates";
import { Section } from "#/components/layout/Section";
import { Button } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { useLeadOwner, waitingLeadsQuery } from "#/features/leads/leadQueries";

/** Leads that are likely to be forgotten, for the home page. */
export function WaitingLeads() {
	const leads = useInfiniteQuery(waitingLeadsQuery(useLeadOwner()));
	const seesAll = useCan("leads.all");
	return (
		<Section title="Leads without a next step">
			<DataState
				query={leads}
				isEmpty={({ pages }) => pages[0]?.items.length === 0}
				empty={<p>Each open lead has a next step.</p>}
			>
				{({ pages }) => (
					<ul aria-label="Leads without a next step" className="grid">
						{pages
							.flatMap(({ items }) => items)
							.map(({ id, title, companyName, ownerName, createdAt }) => (
								<li
									key={id}
									className="flex flex-wrap items-baseline gap-x-3 border-b py-2 first:pt-0 last:border-b-0 last:pb-0"
								>
									<Link
										to="/leads/$leadId"
										params={{ leadId: id ?? "" }}
										className="font-medium wrap-anywhere text-foreground underline-offset-4 hover:underline"
									>
										{title}
									</Link>
									<span className="wrap-anywhere">{companyName}</span>
									{seesAll && <span className="text-muted-foreground">{ownerName}</span>}
									<time
										dateTime={createdAt ?? undefined}
										className="font-mono text-xs text-muted-foreground sm:ml-auto"
									>
										{createdAt && day(createdAt)}
									</time>
								</li>
							))}
					</ul>
				)}
			</DataState>
			{leads.hasNextPage && (
				<Button
					variant="outline"
					className="justify-self-start"
					disabled={leads.isFetchingNextPage}
					focusableWhenDisabled
					onClick={() => leads.fetchNextPage()}
				>
					Show more
				</Button>
			)}
		</Section>
	);
}
