import { Menu } from "@base-ui/react/menu";
import { Link } from "@tanstack/react-router";
import { CircleUser, KeyRound, LogOut, UsersRound } from "lucide-react";
import { errorText } from "#/api/ApiError";
import { Avatar, pictureOf } from "#/components/people/Avatar";
import { MENU, MENU_ITEM, MENU_LINE } from "#/components/ui/menu";
import { useMe, useSignOut } from "#/features/auth/authQueries";
import { DEMO } from "#/features/auth/demo";

export function UserMenu() {
	const me = useMe();
	const signOut = useSignOut();
	return (
		<>
			{signOut.error && (
				<p role="alert" className="text-xs text-destructive">
					{errorText(signOut.error)}
				</p>
			)}
			<Menu.Root>
				<Menu.Trigger className="grid size-8 place-items-center rounded-full">
					<Avatar name={me.name} picture={pictureOf(me.avatar)} size="small" />
					<span className="sr-only">
						<span>{me.name}</span> your account
					</span>
				</Menu.Trigger>
				<Menu.Portal>
					<Menu.Positioner align="end" sideOffset={6} collisionPadding={8} className="z-20">
						<Menu.Popup className={`${MENU} min-w-56`}>
							<div className="flex items-center gap-2.5 px-2 py-1.5">
								<Avatar name={me.name} picture={pictureOf(me.avatar)} />
								<div className="min-w-0 leading-tight">
									<p className="truncate font-medium">{me.name}</p>
									<p className="truncate text-xs text-muted-foreground">{me.login}</p>
								</div>
							</div>
							<Menu.Separator className={MENU_LINE} />
							<Menu.LinkItem closeOnClick className={MENU_ITEM} render={<Link to="/profile" />}>
								<CircleUser aria-hidden />
								Your profile
							</Menu.LinkItem>
							<Menu.LinkItem
								closeOnClick
								className={MENU_ITEM}
								render={<Link to="/change-password" />}
							>
								<KeyRound aria-hidden />
								Change password
							</Menu.LinkItem>
							{DEMO.password && (
								<Menu.LinkItem
									closeOnClick
									className={MENU_ITEM}
									render={<Link to="/quicklogin" />}
								>
									<UsersRound aria-hidden />
									Switch person
								</Menu.LinkItem>
							)}
							<Menu.Separator className={MENU_LINE} />
							<Menu.Item
								className={MENU_ITEM}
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
		</>
	);
}
