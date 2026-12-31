import { cn } from "cn";

/** The slots of a punched card, as for a Jacquard loom. */
export function BrandMark({ className }: { className?: string }) {
	return (
		<span
			aria-hidden="true"
			className={cn("grid size-6 shrink-0 place-items-center rounded-md bg-primary", className)}
		>
			<svg viewBox="0 0 12 14" className="h-3.5 fill-primary-foreground" aria-hidden="true">
				<path d="M0 3h2.5v8H0zM4.75 0h2.5v8h-2.5zM9.5 6H12v8H9.5z" />
			</svg>
		</span>
	);
}
