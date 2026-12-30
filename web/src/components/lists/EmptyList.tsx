import { Button } from "#/components/ui/button";

type Props = {
	page: number | undefined;
	filtered: boolean;
	/** Says that nothing matches the filters. */
	noMatch: string;
	/** Says that there is nothing at all. */
	nothing: string;
	onFirstPage: () => void;
	onClear: () => void;
};

/** Why a list has no rows, and the way out. */
export function EmptyList({ page, filtered, noMatch, nothing, onFirstPage, onClear }: Props) {
	if (!page && !filtered) {
		return <p>{nothing}</p>;
	}
	return (
		<div className="flex flex-wrap items-center gap-x-4 gap-y-3">
			<p>{page ? "There is nothing on this page." : noMatch}</p>
			<Button variant="outline" onClick={page ? onFirstPage : onClear}>
				{page ? "Go to the first page" : "Clear filters"}
			</Button>
		</div>
	);
}
