import { type ReactNode, useId } from "react";

type Props = {
	title: string;
	/** A button next to the heading. */
	action?: ReactNode;
	children: ReactNode;
};

/** A part of a page: a white box with its heading. A table in it reaches the edges. */
export function Section({ title, action, children }: Props) {
	const id = useId();
	return (
		<section
			aria-labelledby={id}
			data-panel
			className="min-w-0 overflow-clip rounded-lg border bg-card"
		>
			<div className="flex min-h-11 items-center justify-between gap-2 px-4 py-1.5">
				<h2 id={id} className="text-sm">
					{title}
				</h2>
				{action}
			</div>
			<div className="grid content-start gap-4 border-t px-4 py-4 has-[table]:md:py-0">
				{children}
			</div>
		</section>
	);
}
