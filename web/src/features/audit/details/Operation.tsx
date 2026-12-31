import { useInfiniteQuery } from "@tanstack/react-query";
import { DataState } from "#/components/data/DataState";
import { ChangeLines } from "#/components/history/ChangeEntry";
import { Button } from "#/components/ui/button";
import { operationQuery } from "#/features/audit/auditQueries";
import { KindMark } from "#/features/audit/ChangeList";
import { type Change, type Group, groupsOf, recordOf } from "#/features/audit/changes";
import { tableOf } from "#/features/audit/tables";
import { valueText } from "#/features/audit/values";

type Props = {
	/** The one from which the window was opened. */
	change: Change;
	people: ReadonlyMap<string, string> | undefined;
};

/** All that one person changed with one click, by the record. */
export function Operation({ change, people }: Props) {
	const operation = useInfiniteQuery(operationQuery(change.id));
	return (
		<div className="grid gap-4">
			<DataState
				query={operation}
				isEmpty={({ pages }) => (pages[0]?.total ?? 0) <= 1}
				empty={<p>Nothing else was changed together with it.</p>}
			>
				{({ pages }) => {
					const changes = pages.flatMap((page) => page.changes);
					const total = pages[0]?.total ?? 0;
					return (
						<>
							<p role="status" className="text-muted-foreground">
								{changes.length < total
									? `The first ${changes.length} of ${total} changes made together.`
									: `${total} changes made together.`}
							</p>
							<ol aria-label="Changed together" className="grid">
								{groupsOf(changes).map((group) => (
									<Record key={group.key} group={group} openedId={change.id} people={people} />
								))}
							</ol>
						</>
					);
				}}
			</DataState>
			{operation.hasNextPage && (
				<Button
					variant="outline"
					className="justify-self-start"
					disabled={operation.isFetchingNextPage}
					focusableWhenDisabled
					onClick={() => operation.fetchNextPage()}
				>
					Show more changes
				</Button>
			)}
		</div>
	);
}

type RecordProps = { group: Group; openedId: number; people: Props["people"] };

function Record({ group: { table, changes }, openedId, people }: RecordProps) {
	const { name, columns } = tableOf(table);
	const [first] = changes;
	// Any of its entries may have the name.
	const named = changes.find(({ recordName }) => recordName) ?? first;
	return (
		<li className="grid gap-2 border-b py-3 first:pt-0 last:border-b-0 last:pb-0">
			<p className="wrap-anywhere">
				<span className="text-muted-foreground">{name}</span>{" "}
				<span className="font-medium">{named && recordOf(named, people)}</span>
			</p>
			{changes.map((change) => (
				<div key={change.id} className="grid gap-1.5">
					<p className="flex flex-wrap items-center gap-2">
						<KindMark change={change} />
						{change.id === openedId && <span className="text-xs font-medium">This change</span>}
					</p>
					<ChangeLines
						row={change}
						columns={columns}
						show={(column, value) => valueText(table, column, value, people)}
					/>
				</div>
			))}
		</li>
	);
}
