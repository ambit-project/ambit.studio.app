import { cn } from "cn";

const TONES = {
	success: { badge: "border-success-line bg-success-soft text-success-strong", dot: "bg-success" },
	warning: { badge: "border-warning-line bg-warning-soft text-warning-strong", dot: "bg-warning" },
	danger: { badge: "border-danger-line bg-danger-soft text-danger-strong", dot: "bg-danger" },
	info: { badge: "border-info-line bg-info-soft text-info-strong", dot: "bg-info" },
	neutral: { badge: "border-neutral-line bg-neutral-soft text-neutral-strong", dot: "bg-neutral" },
};

/** A small badge: a dot and the word. The colour alone never says anything. */
export function StatusMark({ tone, children }: { tone: keyof typeof TONES; children: string }) {
	return (
		<span
			className={cn(
				"inline-flex h-5.5 items-center gap-1.5 rounded-md border px-1.75 text-xs font-medium whitespace-nowrap",
				TONES[tone].badge,
			)}
		>
			<span className={cn("size-1.5 shrink-0 rounded-full", TONES[tone].dot)} aria-hidden />
			{children}
		</span>
	);
}
