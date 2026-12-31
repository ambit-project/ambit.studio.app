import type { ReactNode } from "react";
import { BrandMark } from "#/components/layout/BrandMark";
import { ThemeSwitch } from "#/components/theme/ThemeSwitch";

/** Pages before the application itself: only the mark and one form. */
export function AuthLayout({ children }: { children: ReactNode }) {
	return (
		<div className="grid min-h-dvh grid-rows-[auto_1fr]">
			<header className="flex h-14 items-center gap-2.5 px-4 text-base font-semibold tracking-tight md:px-6">
				<BrandMark />
				<span className="flex-1">Studio</span>
				<ThemeSwitch />
			</header>
			<main className="mx-auto grid w-full max-w-96 content-start gap-5 px-4 pt-[12dvh] pb-8">
				{children}
			</main>
		</div>
	);
}
