import type { ReactNode } from "react";
import { BrandMark } from "#/components/layout/BrandMark";

/** Pages before the application itself: the pattern of a punched card and one form. */
export function AuthLayout({ children }: { children: ReactNode }) {
	return (
		<div className="grid min-h-dvh grid-rows-[auto_1fr] md:grid-cols-[1fr_minmax(26rem,1.1fr)] md:grid-rows-1">
			<header className="relative flex flex-col justify-between gap-6 overflow-hidden bg-ink px-4 py-5 text-ink-foreground md:px-9 md:py-8">
				<PunchedCard />
				<span className="relative flex items-center gap-2.5 text-xl font-bold">
					<BrandMark />
					Studio
				</span>
				<p className="relative max-w-[18ch] text-2xl leading-tight font-bold md:text-4xl">
					From the first call to a finished project.
				</p>
			</header>
			<main className="mx-auto grid w-full max-w-106 content-start gap-5 px-4 py-8 md:content-center md:px-6">
				{children}
			</main>
		</div>
	);
}

function PunchedCard() {
	return (
		<svg className="absolute inset-0 size-full" aria-hidden="true">
			<defs>
				<pattern id="punched" width="96" height="112" patternUnits="userSpaceOnUse">
					<g className="fill-ink-active">
						<path d="M12 8h7v20h-7zM36 36h7v20h-7zM60 8h7v20h-7zM84 64h7v20h-7zM12 64h7v20h-7zM60 64h7v20h-7zM36 92h7v14h-7zM84 36h7v20h-7z" />
					</g>
				</pattern>
			</defs>
			<rect width="100%" height="100%" fill="url(#punched)" />
		</svg>
	);
}
