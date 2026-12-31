import { Link } from "@tanstack/react-router";
import { cn } from "cn";
import { BookOpenText, ExternalLink, LockKeyhole } from "lucide-react";
import { BrandMark } from "#/components/layout/BrandMark";
import { Tooltip } from "#/components/ui/tooltip";
import { useMe } from "#/features/auth/authQueries";
import { useMenu } from "#/features/shell/useMenu";

type Props = {
	className?: string;
	/** Only icons. Their names are hints then, and a screen reader still reads them. */
	collapsed?: boolean;
	onNavigate?: () => void;
};

const ITEM =
	"group relative flex h-10 items-center gap-2.5 rounded-md px-2 text-sidebar-muted transition-colors duration-100 hover:bg-sidebar-accent/60 hover:text-sidebar-foreground aria-[current=page]:bg-sidebar-accent aria-[current=page]:font-medium aria-[current=page]:text-sidebar-foreground aria-[current=page]:before:absolute aria-[current=page]:before:inset-y-1.5 aria-[current=page]:before:left-0 aria-[current=page]:before:w-0.5 aria-[current=page]:before:rounded-full aria-[current=page]:before:bg-brand md:h-7.5";

export function SideMenu({ className, collapsed = false, onNavigate }: Props) {
	const menu = useMenu();
	const { hasApiPage } = useMe();
	const text = collapsed ? "sr-only" : "flex-1 truncate";
	return (
		<div className={cn("flex flex-col bg-sidebar text-sidebar-foreground", className)}>
			<nav aria-label="Main" className="min-h-0 flex-1 overflow-x-clip overflow-y-auto pb-4">
				<Link
					to="/"
					onClick={onNavigate}
					className="flex h-12 items-center gap-2.5 px-4 text-base font-semibold tracking-tight"
				>
					<BrandMark />
					<span className={collapsed ? "sr-only" : undefined}>Studio</span>
				</Link>
				{menu.map(({ name, pages }) => (
					<div key={name ?? ""}>
						{name && <Heading name={name} collapsed={collapsed} />}
						<ul className="grid gap-px px-2.5">
							{pages.map(({ to, title, icon: Icon, allowed }) => (
								<li key={to}>
									<Tooltip text={title} side="right" disabled={!collapsed}>
										<Link
											to={to}
											activeOptions={{ exact: to === "/", includeSearch: false }}
											onClick={onNavigate}
											className={cn(ITEM, collapsed && "justify-center")}
										>
											<Icon
												className="size-4 shrink-0 group-aria-[current=page]:text-brand-strong"
												aria-hidden
											/>
											<span className={text}>{title}</span>
											{!allowed && (
												<LockKeyhole
													className={cn("size-3 shrink-0", collapsed && "sr-only")}
													role="img"
													aria-label="no access"
												/>
											)}
										</Link>
									</Tooltip>
								</li>
							))}
						</ul>
					</div>
				))}
				{hasApiPage && (
					<div>
						<Heading name="Developers" collapsed={collapsed} />
						<div className="px-2.5">
							<Tooltip text="API documentation" side="right" disabled={!collapsed}>
								{/* A page of the gateway, not of this application, so the router does not know it. */}
								<a
									href="/scalar/"
									target="_blank"
									rel="noreferrer"
									onClick={onNavigate}
									className={cn(ITEM, collapsed && "justify-center")}
								>
									<BookOpenText className="size-4 shrink-0" aria-hidden />
									<span className={text}>API documentation</span>
									<ExternalLink
										className={cn("size-3 shrink-0", collapsed && "sr-only")}
										role="img"
										aria-label="opens in a new tab"
									/>
								</a>
							</Tooltip>
						</div>
					</div>
				)}
			</nav>
		</div>
	);
}

const Heading = ({ name, collapsed }: { name: string; collapsed: boolean }) =>
	collapsed ? (
		<div className="mx-4 my-2 border-t">
			<h2 className="sr-only">{name}</h2>
		</div>
	) : (
		<h2 className="px-4.5 pt-4 pb-1.5 text-xs font-medium text-sidebar-muted">{name}</h2>
	);
