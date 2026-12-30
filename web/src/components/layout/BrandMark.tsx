import { cn } from "cn";

/** A small punched card, as for a Jacquard loom. */
export function BrandMark({ className }: { className?: string }) {
	return (
		<svg viewBox="0 0 26 18" aria-hidden="true" className={cn("w-6.5 fill-signal", className)}>
			<path
				fillRule="evenodd"
				d="M6 0h20v18H0V6zM7 8v6h2V8zm5-4v6h2V4zm5 4v6h2V8z"
				clipRule="evenodd"
			/>
		</svg>
	);
}
