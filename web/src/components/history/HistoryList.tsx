import { useInfiniteQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { ChangeEntry, type Show } from "#/components/history/ChangeEntry";
import type { Columns } from "#/components/history/changes";
import type { historyOptions } from "#/components/history/historyOptions";
import { Button } from "#/components/ui/button";

export type HistoryProps = {
	query: ReturnType<typeof historyOptions>;
	columns: Columns;
	show: Show;
};

/** All changes of one record, the newest first. Asked only when it is on the screen. */
export function HistoryList({ query, columns, show }: HistoryProps) {
	const changes = useInfiniteQuery(query);
	return (
		<>
			<DataState
				query={changes}
				isEmpty={({ pages }) => pages[0]?.items.length === 0}
				empty={<p>Nothing has changed yet.</p>}
			>
				{({ pages }) => (
					<ol aria-label="Changes" className="grid">
						{pages
							.flatMap(({ items }) => items)
							.map((row) => (
								<li key={row.id} className="border-b py-3 first:pt-0 last:border-b-0 last:pb-0">
									<ChangeEntry row={row} columns={columns} show={show} />
								</li>
							))}
					</ol>
				)}
			</DataState>
			{changes.hasNextPage && (
				<Button
					variant="outline"
					className="justify-self-start"
					disabled={changes.isFetchingNextPage}
					focusableWhenDisabled
					onClick={() => changes.fetchNextPage()}
				>
					Show older changes
				</Button>
			)}
		</>
	);
}
