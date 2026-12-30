import { cn } from "cn";

const TONES = {
	success: "bg-success",
	warning: "bg-warning",
	danger: "bg-danger",
	info: "bg-info",
	neutral: "bg-neutral",
};

/** A punched slot and the word. The colour alone never says anything. */
export function StatusMark({ tone, children }: { tone: keyof typeof TONES; children: string }) {
	return (
		<span className="inline-flex items-center gap-1.75 whitespace-nowrap">
			<span className={cn("h-3.25 w-1.25 shrink-0 rounded-[1px]", TONES[tone])} aria-hidden />
			{children}
		</span>
	);
}
