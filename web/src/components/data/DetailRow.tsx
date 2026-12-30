import type { ReactNode } from "react";

/** One value of a card with its name. Belongs in a dl. Says when there is nothing, so nobody looks for it. */
export function DetailRow({ name, children }: { name: string; children: ReactNode }) {
	return (
		<div className="grid grid-cols-[5.5rem_1fr] gap-x-2">
			<dt className="text-muted-foreground">{name}</dt>
			<dd className="min-w-0 wrap-anywhere">
				{children || <span className="text-muted-foreground">Not given</span>}
			</dd>
		</div>
	);
}
