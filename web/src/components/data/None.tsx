/** An empty cell of a table. A screen reader says the words. */
export function None() {
	return (
		<span className="text-muted-foreground">
			<span aria-hidden>–</span>
			<span className="sr-only">Not given</span>
		</span>
	);
}
