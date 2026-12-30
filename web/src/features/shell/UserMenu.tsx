import { Menu } from "@base-ui/react/menu";
import { Link } from "@tanstack/react-router";
import { ChevronsUpDown, CircleUser, KeyRound, LogOut, UsersRound } from "lucide-react";
import { errorText } from "#/api/ApiError";
import { Avatar, pictureOf } from "#/components/people/Avatar";
import { useMe, useSignOut } from "#/features/auth/authQueries";
import { DEMO } from "#/features/auth/demo";

const ITEM =
	"flex h-10 w-full items-center gap-2.5 px-3.5 outline-none data-highlighted:bg-accent md:h-8.5 [&_svg]:size-4";

export function UserMenu({ onNavigate }: { onNavigate?: () => void }) {
	const me = useMe();
	const signOut = useSignOut();
	return (
		<div className="border-t border-ink-active">
			{signOut.error && (
				<p role="alert" className="px-4 pt-2 text-xs">
					{errorText(signOut.error)}
				</p>
			)}
			<Menu.Root>
				<Menu.Trigger className="flex min-h-12 w-full items-center gap-2.5 px-4 py-2 text-left hover:bg-ink-active/60">
					<Avatar name={me.name} picture={pictureOf(me.avatar)} />
					<span className="min-w-0 flex-1 leading-tight">
						<span className="block truncate font-semibold">{me.name}</span>
						<span className="block truncate text-xs text-ink-muted">{me.login}</span>
						<span className="sr-only">your account</span>
					</span>
					<ChevronsUpDown className="size-4 shrink-0" aria-hidden />
				</Menu.Trigger>
				<Menu.Portal>
					<Menu.Positioner side="top" align="start" sideOffset={6} collisionPadding={8}>
						<Menu.Popup className="min-w-52 rounded-md border bg-popover py-1 text-popover-foreground shadow-dialog outline-none">
							<Menu.LinkItem
								closeOnClick
								className={ITEM}
								onClick={onNavigate}
								render={<Link to="/profile" />}
							>
								<CircleUser aria-hidden />
								Your profile
							</Menu.LinkItem>
							<Menu.LinkItem
								closeOnClick
								className={ITEM}
								onClick={onNavigate}
								render={<Link to="/change-password" />}
							>
								<KeyRound aria-hidden />
								Change password
							</Menu.LinkItem>
							{DEMO.password && (
								<Menu.LinkItem
									closeOnClick
									className={ITEM}
									onClick={onNavigate}
									render={<Link to="/quicklogin" />}
								>
									<UsersRound aria-hidden />
									Switch person
								</Menu.LinkItem>
							)}
							<Menu.Item
								className={ITEM}
								disabled={signOut.isPending}
								onClick={() => signOut.mutate()}
							>
								<LogOut aria-hidden />
								Sign out
							</Menu.Item>
						</Menu.Popup>
					</Menu.Positioner>
				</Menu.Portal>
			</Menu.Root>
		</div>
	);
}
