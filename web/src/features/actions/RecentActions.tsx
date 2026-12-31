import { useInfiniteQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { ACTION_KINDS, type ActionKind } from "#/components/data/actionKinds";
import { DataState } from "#/components/data/DataState";
import { dayAndTime } from "#/components/data/dates";
import { Section } from "#/components/layout/Section";
import { actionsQuery } from "#/features/actions/actionQueries";

const MOST = 8;

/** The latest calls, e-mails and meetings, for the home page. */
export function RecentActions() {
	const actions = useInfiniteQuery(actionsQuery(undefined));
	return (
		<Section title="Recent activity">
			<DataState
				query={actions}
				isEmpty={({ pages }) => pages[0]?.items.length === 0}
				empty={<p>Nobody has logged anything yet.</p>}
			>
				{({ pages }) => (
					<ul aria-label="Recent activity" className="grid gap-3.5">
						{(pages[0]?.items ?? []).slice(0, MOST).map((action) => {
							const { name, icon: Icon } = ACTION_KINDS[action.kind as ActionKind];
							return (
								<li key={action.id} className="flex gap-3">
									<span className="grid size-7 shrink-0 place-items-center rounded-md border bg-muted">
										<Icon className="size-3.5 text-muted-foreground" aria-label={name} />
									</span>
									<div className="min-w-0 flex-1">
										<p className="truncate">
											<Link
												to="/companies/$companyId"
												params={{ companyId: action.companyId }}
												className="font-medium underline-offset-4 hover:underline"
											>
												{action.companyName}
											</Link>
										</p>
										<p className="flex flex-wrap gap-x-2 text-xs text-muted-foreground">
											{action.userName}
											<time dateTime={action.happenedAt} className="font-mono">
												{dayAndTime(action.happenedAt)}
											</time>
										</p>
									</div>
								</li>
							);
						})}
					</ul>
				)}
			</DataState>
		</Section>
	);
}
