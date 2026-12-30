import { Dialog } from "@base-ui/react/dialog";
import { Link, useMatches } from "@tanstack/react-router";
import { ChevronRight, Menu, X } from "lucide-react";
import { type ReactNode, useState } from "react";
import { BrandMark } from "#/components/layout/BrandMark";
import { useCan } from "#/features/auth/authQueries";
import { NoAccessPage } from "#/features/shell/NoAccessPage";
import { SideMenu } from "#/features/shell/SideMenu";

/** The menu and the path around every page of a signed-in person. */
export function AppLayout({ children }: { children: ReactNode }) {
	const page = useMatches({ select: (matches) => matches.at(-1)?.staticData });
	const allowed = useCan(page?.permission);
	return (
		<div className="min-h-dvh md:flex">
			{/* The first stop of the Tab key, so nobody has to go through the menu on every page. */}
			<a
				href="#content"
				className="fixed top-2 left-2 z-10 -translate-y-20 rounded-md bg-card px-3 py-1.5 font-semibold shadow-dialog focus:translate-y-0"
			>
				Skip to content
			</a>
			<SideMenu className="sticky top-0 h-dvh w-58 shrink-0 max-md:hidden print:hidden" />
			<PhoneBar />
			<div className="min-w-0 flex-1">
				<nav
					aria-label="Path"
					className="flex h-13 items-center border-b bg-card px-6 max-md:hidden print:hidden"
				>
					<ol className="flex items-center gap-1.5">
						{page?.group && (
							<li className="flex items-center gap-1.5 text-muted-foreground">
								{page.group}
								<ChevronRight className="size-3.5" aria-hidden />
							</li>
						)}
						{allowed && page?.parent && (
							<li className="flex items-center gap-1.5 text-muted-foreground">
								<Link to={page.parent.to} className="underline-offset-4 hover:underline">
									{page.parent.title}
								</Link>
								<ChevronRight className="size-3.5" aria-hidden />
							</li>
						)}
						<li aria-current="page" className="font-semibold">
							{page?.title}
						</li>
					</ol>
				</nav>
				<div id="content" tabIndex={-1} className="outline-none">
					{page?.permission && !allowed ? <NoAccessPage permission={page.permission} /> : children}
				</div>
			</div>
		</div>
	);
}

/** On a phone the whole menu slides in from the left. */
function PhoneBar() {
	const [open, setOpen] = useState(false);
	return (
		<header className="flex h-12 items-center gap-1.5 bg-ink px-1.5 text-ink-foreground md:hidden print:hidden">
			<Dialog.Root open={open} onOpenChange={setOpen}>
				<Dialog.Trigger
					aria-label="Open menu"
					className="grid size-10 place-items-center rounded-md"
				>
					<Menu className="size-5" aria-hidden />
				</Dialog.Trigger>
				<Dialog.Portal>
					<Dialog.Backdrop className="fixed inset-0 bg-ink/45 md:hidden" />
					<Dialog.Popup className="fixed inset-y-0 left-0 w-68 bg-ink shadow-dialog transition-transform data-ending-style:-translate-x-full data-starting-style:-translate-x-full md:hidden">
						<Dialog.Title className="sr-only">Menu</Dialog.Title>
						<SideMenu className="h-full" onNavigate={() => setOpen(false)} />
						<Dialog.Close
							aria-label="Close menu"
							className="absolute top-1.5 right-1 grid size-10 place-items-center rounded-md text-ink-foreground"
						>
							<X className="size-5" aria-hidden />
						</Dialog.Close>
					</Dialog.Popup>
				</Dialog.Portal>
			</Dialog.Root>
			<BrandMark />
			<span className="text-lg font-bold">Studio</span>
		</header>
	);
}
