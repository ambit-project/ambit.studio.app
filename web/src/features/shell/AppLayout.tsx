import { Dialog } from "@base-ui/react/dialog";
import { Link, useMatches } from "@tanstack/react-router";
import { ChevronRight, Menu, PanelLeft, X } from "lucide-react";
import { type ReactNode, useState } from "react";
import { usePersisted } from "#/components/storage/usePersisted";
import { ThemeSwitch } from "#/components/theme/ThemeSwitch";
import { Button } from "#/components/ui/button";
import { Tooltip, TooltipProvider } from "#/components/ui/tooltip";
import { useCan } from "#/features/auth/authQueries";
import { NoAccessPage } from "#/features/shell/NoAccessPage";
import { Notices } from "#/features/shell/Notices";
import { SideMenu } from "#/features/shell/SideMenu";
import { UserMenu } from "#/features/shell/UserMenu";

/** The menu and the bar around every page of a signed-in person. */
export function AppLayout({ children }: { children: ReactNode }) {
	const page = useMatches({ select: (matches) => matches.at(-1)?.staticData });
	const allowed = useCan(page?.permission);
	const [menu, setMenu] = usePersisted("menu");
	const collapsed = menu === "narrow";
	return (
		<TooltipProvider delay={300}>
			<div className="min-h-dvh md:flex">
				{/* The first stop of the Tab key, so nobody has to go through the menu on every page. */}
				<a
					href="#content"
					className="fixed top-2 left-2 z-20 -translate-y-20 rounded-md border bg-popover px-3 py-1.5 font-medium shadow-dialog focus:translate-y-0"
				>
					Skip to content
				</a>
				<SideMenu
					collapsed={collapsed}
					className={`sticky top-0 h-dvh shrink-0 border-r border-sidebar-border transition-[width] duration-150 max-md:hidden print:hidden ${collapsed ? "w-14" : "w-56"}`}
				/>
				<div className="min-w-0 flex-1">
					<header className="sticky top-0 z-10 flex h-12 items-center gap-1 border-b bg-background px-2 md:px-4 print:hidden">
						<PhoneMenu />
						<Tooltip text={collapsed ? "Widen the menu" : "Narrow the menu"}>
							<Button
								variant="ghost"
								size="icon"
								className="-ml-1.5 text-muted-foreground max-md:hidden"
								aria-label="Narrow menu"
								aria-pressed={collapsed}
								onClick={() => setMenu(collapsed ? null : "narrow")}
							>
								<PanelLeft aria-hidden />
							</Button>
						</Tooltip>
						<Path page={page} allowed={allowed} />
						<Notices />
						<ThemeSwitch />
						<UserMenu />
					</header>
					<div id="content" tabIndex={-1} className="outline-none">
						{page?.permission && !allowed ? (
							<NoAccessPage permission={page.permission} />
						) : (
							children
						)}
					</div>
				</div>
			</div>
		</TooltipProvider>
	);
}

type PathProps = {
	page: ReturnType<typeof useMatches>[number]["staticData"] | undefined;
	allowed: boolean;
};

/** Where the person is. On a phone there is only room for the page itself. */
function Path({ page, allowed }: PathProps) {
	const before = "flex shrink-0 items-center gap-1.5 text-muted-foreground max-md:hidden";
	return (
		<nav aria-label="Path" className="min-w-0 flex-1 px-1">
			<ol className="flex items-center gap-1.5">
				{page?.group && (
					<li className={before}>
						{page.group}
						<ChevronRight className="size-3.5" aria-hidden />
					</li>
				)}
				{allowed && page?.parent && (
					<li className={before}>
						<Link to={page.parent.to} className="hover:text-foreground">
							{page.parent.title}
						</Link>
						<ChevronRight className="size-3.5" aria-hidden />
					</li>
				)}
				<li aria-current="page" className="truncate font-medium">
					{page?.title}
				</li>
			</ol>
		</nav>
	);
}

/** On a phone the whole menu slides in from the left. */
function PhoneMenu() {
	const [open, setOpen] = useState(false);
	return (
		<Dialog.Root open={open} onOpenChange={setOpen}>
			<Dialog.Trigger
				aria-label="Open menu"
				className="grid size-10 place-items-center rounded-md md:hidden"
			>
				<Menu className="size-5" aria-hidden />
			</Dialog.Trigger>
			<Dialog.Portal>
				<Dialog.Backdrop className="fixed inset-0 z-20 bg-overlay md:hidden" />
				<Dialog.Popup className="fixed inset-y-0 left-0 z-20 w-68 border-r bg-sidebar shadow-dialog transition-transform duration-200 data-ending-style:-translate-x-full data-starting-style:-translate-x-full md:hidden">
					<Dialog.Title className="sr-only">Menu</Dialog.Title>
					<SideMenu className="h-full" onNavigate={() => setOpen(false)} />
					<Dialog.Close
						aria-label="Close menu"
						className="absolute top-1 right-1 grid size-10 place-items-center rounded-md text-sidebar-muted"
					>
						<X className="size-5" aria-hidden />
					</Dialog.Close>
				</Dialog.Popup>
			</Dialog.Portal>
		</Dialog.Root>
	);
}
