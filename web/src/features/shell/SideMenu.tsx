import { Link } from "@tanstack/react-router";
import { cn } from "cn";
import { LockKeyhole } from "lucide-react";
import { BrandMark } from "#/components/layout/BrandMark";
import { UserMenu } from "#/features/shell/UserMenu";
import { useMenu } from "#/features/shell/useMenu";

type Props = { className?: string; onNavigate?: () => void };

export function SideMenu({ className, onNavigate }: Props) {
	const menu = useMenu();
	return (
		<div className={cn("flex flex-col bg-ink text-ink-foreground", className)}>
			<nav aria-label="Main" className="min-h-0 flex-1 overflow-y-auto pb-4">
				<Link
					to="/"
					onClick={onNavigate}
					className="flex h-13 items-center gap-2.5 px-4 text-lg font-bold"
				>
					<BrandMark />
					Studio
				</Link>
				{menu.map(({ name, pages }) => (
					<div key={name ?? ""}>
						{name && (
							<h2 className="px-4 pt-4 pb-1 text-xs font-semibold text-ink-muted">{name}</h2>
						)}
						<ul className="px-1.5">
							{pages.map(({ to, title, icon: Icon, allowed }) => (
								<li key={to}>
									<Link
										to={to}
										activeOptions={{ exact: to === "/", includeSearch: false }}
										onClick={onNavigate}
										className="group relative flex h-10 items-center gap-2.5 rounded-md px-3 hover:bg-ink-active/60 aria-[current=page]:bg-ink-active aria-[current=page]:font-semibold md:h-8"
									>
										<span
											className="absolute left-0 h-4 w-0.75 rounded-[1px] group-aria-[current=page]:bg-signal"
											aria-hidden
										/>
										<Icon className="size-4 shrink-0 text-ink-muted" aria-hidden />
										<span className={cn("flex-1", !allowed && "text-ink-muted")}>{title}</span>
										{!allowed && (
											<LockKeyhole
												className="size-3.5 shrink-0 text-ink-muted"
												role="img"
												aria-label="no access"
											/>
										)}
									</Link>
								</li>
							))}
						</ul>
					</div>
				))}
			</nav>
			<UserMenu onNavigate={onNavigate} />
		</div>
	);
}
