import { Link, type LinkProps } from "@tanstack/react-router";
import { cn } from "cn";

type TileProps = Pick<LinkProps, "to" | "search"> & {
	name: string;
	value: number | null | undefined;
	/** Anything above zero should not be there. */
	warns?: boolean;
};

/** How much of something there is. It leads to where that can be dealt with. */
export function Tile({ name, value, warns, ...link }: TileProps) {
	const count = value ?? 0;
	return (
		<li>
			<Link
				{...link}
				className="grid h-full content-between gap-0.5 rounded-lg border bg-card px-4 py-3 hover:border-line hover:bg-accent"
			>
				<span className="text-muted-foreground">{name}</span>
				<span
					className={cn("text-2xl font-bold tabular-nums", warns && count > 0 && "text-warning")}
				>
					{count}
				</span>
			</Link>
		</li>
	);
}
