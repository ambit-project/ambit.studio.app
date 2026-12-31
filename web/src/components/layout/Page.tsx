import { cn } from "cn";
import type { ReactNode } from "react";

type Props = {
	title: string;
	/** One sentence about what the page is for. */
	description?: ReactNode;
	/** Before the title, e.g. an avatar. */
	before?: ReactNode;
	/** Next to the title, e.g. a status. */
	beside?: ReactNode;
	/** Buttons next to the title. */
	actions?: ReactNode;
	/** For one record, up to 1120 px. The buttons next to the title end where its content does. */
	card?: boolean;
	/** For tables with few columns, up to 1280 px. */
	narrow?: boolean;
	/** For content that gets wider columns, not wider gaps, e.g. a board or a calendar. Up to 2336 px, a 2K screen next to the menu. */
	wide?: boolean;
	children: ReactNode;
};

/**
 * A page with its title. Every page has a widest size, because on a very wide screen the ends of a row would be too far apart.
 * Without a choice it is the one for lists: 1696 px, a Full HD screen next to the menu.
 */
export function Page({
	title,
	description,
	before,
	beside,
	actions,
	card,
	narrow,
	wide,
	children,
}: Props) {
	return (
		<main
			className={cn(
				"grid max-w-424 grid-cols-1 gap-4 px-4 py-5 md:px-6",
				card && "max-w-280",
				narrow && "max-w-7xl",
				wide && "max-w-584",
			)}
		>
			<div className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
				<div className="flex min-w-0 flex-wrap items-center gap-x-3.5 gap-y-1">
					{before}
					<h1 className="wrap-anywhere">{title}</h1>
					{beside}
					{description && <p className="w-full text-muted-foreground">{description}</p>}
				</div>
				{actions}
			</div>
			{children}
		</main>
	);
}
