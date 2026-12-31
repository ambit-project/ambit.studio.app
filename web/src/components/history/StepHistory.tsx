import { ArrowRight } from "lucide-react";
import type { ReactNode } from "react";
import { dayAndTime } from "#/components/data/dates";

type Props = {
	label: string;
	steps: {
		id: number;
		/** Nothing when the record was added. */
		from: string | null;
		to: string;
		actorName: string | null;
		changedAt: string;
		/** What the person wrote about it. */
		comment?: string | null;
	}[];
	mark: (code: string) => ReactNode;
};

/** From which state to which, who did it and when, and what they wrote. */
export function StepHistory({ label, steps, mark }: Props) {
	return (
		<ol aria-label={label} className="grid">
			{steps.map(({ id, from, to, actorName, changedAt, comment }) => (
				<li
					key={id}
					className="flex flex-wrap items-center gap-x-4 gap-y-0.5 border-b py-2 first:pt-0 last:border-b-0 last:pb-0"
				>
					<time dateTime={changedAt} className="font-mono text-xs text-muted-foreground">
						{dayAndTime(changedAt)}
					</time>
					<span className="flex items-center gap-2 sm:min-w-56">
						{from && (
							<>
								{mark(from)}
								<ArrowRight className="size-3.5 text-muted-foreground" aria-label="to" />
							</>
						)}
						{mark(to)}
					</span>
					<span>{actorName}</span>
					{comment && <p className="w-full wrap-anywhere whitespace-pre-line">{comment}</p>}
				</li>
			))}
		</ol>
	);
}
