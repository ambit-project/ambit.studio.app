import { useInfiniteQuery } from "@tanstack/react-query";
import { ACTION_KINDS, type ActionKind } from "#/components/data/actionKinds";
import { DataState } from "#/components/data/DataState";
import { dayAndTime } from "#/components/data/dates";
import { Section } from "#/components/layout/Section";
import { Button } from "#/components/ui/button";
import { actionsQuery } from "#/features/actions/actionQueries";

/** What has been done, with one company or with all. */
export function ActionList({ companyId }: { companyId: string | undefined }) {
	const actions = useInfiniteQuery(actionsQuery(companyId));
	return (
		<Section title="Actions">
			<DataState
				query={actions}
				isEmpty={({ pages }) => pages[0]?.items.length === 0}
				empty={<p>Nothing has been logged yet.</p>}
			>
				{({ pages }) => (
					<ul aria-label="Actions" className="grid">
						{pages
							.flatMap(({ items }) => items)
							.map(({ id, kind, happenedAt, userName, companyName, comment, leadTitle }) => {
								const { name, icon: Icon } = ACTION_KINDS[kind as ActionKind];
								const about = [!companyId && companyName, leadTitle, userName].filter(Boolean);
								return (
									<li
										key={id}
										className="flex gap-2.5 border-b py-2 first:pt-0 last:border-b-0 last:pb-0"
									>
										<Icon className="mt-1 size-4 shrink-0 text-muted-foreground" aria-hidden />
										<div className="min-w-0 flex-1">
											<div className="flex flex-wrap items-baseline justify-between gap-x-3">
												<span className="font-semibold">{name}</span>
												<time
													dateTime={happenedAt}
													className="font-mono text-xs whitespace-nowrap text-muted-foreground"
												>
													{dayAndTime(happenedAt)}
												</time>
											</div>
											{comment && <p className="wrap-anywhere">{comment}</p>}
											<p className="wrap-anywhere text-muted-foreground">{about.join(" · ")}</p>
										</div>
									</li>
								);
							})}
					</ul>
				)}
			</DataState>
			{actions.hasNextPage && (
				<Button
					variant="outline"
					className="justify-self-start"
					disabled={actions.isFetchingNextPage}
					focusableWhenDisabled
					onClick={() => actions.fetchNextPage()}
				>
					Show older
				</Button>
			)}
		</Section>
	);
}
