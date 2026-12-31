import { Link, type LinkProps } from "@tanstack/react-router";
import type { ReactNode } from "react";

/** Numbers next to each other in one frame. On a phone the last one fills its row. */
export function Tiles({ label, children }: { label: string; children: ReactNode }) {
	return (
		<ul
			aria-label={label}
			className="grid grid-cols-2 gap-px overflow-clip rounded-lg border bg-border md:auto-cols-fr md:grid-flow-col md:grid-cols-none max-md:[&>li:last-child:nth-child(odd)]:col-span-2"
		>
			{children}
		</ul>
	);
}

type TileProps = Pick<LinkProps, "to" | "search"> & {
	name: string;
	value: number | string | null | undefined;
	/** Anything above zero should not be there. */
	warns?: boolean;
};

/** How much of something there is. It leads to where that can be dealt with. */
export function Tile({ name, value, warns, ...link }: TileProps) {
	const count = value ?? 0;
	return (
		<li className="bg-card">
			<Link
				{...link}
				className="grid h-full content-between gap-1 px-4 py-3 outline-offset-[-2px] transition-colors duration-100 hover:bg-accent"
			>
				<span className="text-xs text-muted-foreground">{name}</span>
				<span className="flex items-center gap-2 text-xl leading-7 font-semibold tracking-tight tabular-nums">
					{count}
					{warns && count !== 0 && (
						<span className="size-1.5 rounded-full bg-warning" aria-hidden />
					)}
				</span>
			</Link>
		</li>
	);
}
