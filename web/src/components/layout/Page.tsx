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
	/** For tables with few columns. On a very wide screen the ends of a row would be too far apart. */
	narrow?: boolean;
	/** For one record. The buttons next to the title end where its content does. */
	card?: boolean;
	children: ReactNode;
};

export function Page({
	title,
	description,
	before,
	beside,
	actions,
	narrow,
	card,
	children,
}: Props) {
	return (
		<main
			className={cn(
				"grid grid-cols-1 gap-4 px-4 py-5 md:px-6",
				narrow && "max-w-7xl",
				card && "max-w-280",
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
