import type { ReactNode } from "react";
import { dayAndTime } from "#/components/data/dates";

type Props = {
	icon: ReactNode;
	/** The name, which opens it. */
	children: ReactNode;
	/** A short fact next to the person, e.g. the size. */
	fact: string;
	by: string | null;
	at: string;
	buttons: ReactNode;
};

/** A file or a link: what it is, who added it and when. */
export function ResultRow({ icon, children, fact, by, at, buttons }: Props) {
	return (
		<li className="flex items-start gap-3 [&>svg]:mt-0.5 [&>svg]:size-4 [&>svg]:shrink-0 [&>svg]:text-muted-foreground">
			{icon}
			<div className="grid min-w-0 flex-1 gap-0.5">
				<div className="wrap-anywhere">{children}</div>
				<p className="flex flex-wrap gap-x-2 text-sm text-muted-foreground">
					<span className="font-mono text-xs leading-5 wrap-anywhere">{fact}</span>
					<span>{by ?? "Unknown"}</span>
					<time dateTime={at} className="font-mono text-xs leading-5">
						{dayAndTime(at)}
					</time>
				</p>
			</div>
			<div className="flex shrink-0 gap-1">{buttons}</div>
		</li>
	);
}
