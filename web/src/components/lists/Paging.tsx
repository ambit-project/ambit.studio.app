import { ChevronLeft, ChevronRight } from "lucide-react";
import { errorText } from "#/api/ApiError";
import { type TotalQuery, useTotal } from "#/components/lists/useTotal";
import { Button } from "#/components/ui/button";

export const PAGE_SIZE = 50;

type Props = {
	page: number | undefined;
	/** Rows on this page. */
	rows: number;
	hasMore: boolean;
	total: TotalQuery;
	/** The first page is undefined, so it is not in the address. */
	onPage: (page: number | undefined) => void;
};

/** Counting all rows may be slow, so it waits for a click, and there is no number of pages. */
export function Paging({ page = 1, rows, hasMore, total, onPage }: Props) {
	const before = (page - 1) * PAGE_SIZE;
	const open = (next: number) => onPage(next > 1 ? next : undefined);
	return (
		<nav aria-label="Pages" className="flex flex-wrap items-center gap-2">
			<p role="status" className="font-mono text-xs text-muted-foreground">
				<span className="sr-only">Rows </span>
				{before + 1}–{before + rows}
			</p>
			<Total query={total} />
			{/* A button that has just become unavailable keeps the focus. */}
			<Button
				variant="outline"
				disabled={page === 1}
				focusableWhenDisabled
				onClick={() => open(page - 1)}
			>
				<ChevronLeft aria-hidden />
				Previous
			</Button>
			<Button
				variant="outline"
				disabled={!hasMore}
				focusableWhenDisabled
				onClick={() => open(page + 1)}
			>
				Next
				<ChevronRight aria-hidden />
			</Button>
		</nav>
	);
}

function Total({ query }: { query: TotalQuery }) {
	const { total, error, isCounting, count } = useTotal(query);
	return (
		<>
			<div aria-live="polite" className="mr-auto">
				{total === undefined ? (
					<Button
						variant="link"
						className="px-0"
						aria-busy={isCounting}
						disabled={isCounting}
						focusableWhenDisabled
						onClick={count}
					>
						Count all
					</Button>
				) : (
					<span className="font-mono text-xs text-muted-foreground">
						of {total.toLocaleString("en-GB")}
					</span>
				)}
			</div>
			{error && (
				<p role="alert" className="order-last w-full text-destructive">
					{errorText(error)}
				</p>
			)}
		</>
	);
}
