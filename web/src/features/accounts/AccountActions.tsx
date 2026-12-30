import { Menu } from "@base-ui/react/menu";
import { Ellipsis, KeyRound, Lock, LockOpen, Pencil } from "lucide-react";
import type { AccountResponse } from "#/api/generated/gateway/models";
import { Button } from "#/components/ui/button";

export type AccountAction = "change" | "password" | "block" | "unblock";

const ITEM =
	"flex h-10 w-full items-center gap-2.5 px-3.5 outline-none data-highlighted:bg-accent md:h-8.5 [&_svg]:size-4";

type Props = { account: AccountResponse; onAction: (action: AccountAction) => void };

export function AccountActions({ account, onAction }: Props) {
	return (
		<Menu.Root>
			<Menu.Trigger
				render={
					<Button
						variant="ghost"
						size="icon-sm"
						className="max-md:size-10"
						aria-label={`Actions for ${account.name}`}
					/>
				}
			>
				<Ellipsis aria-hidden />
			</Menu.Trigger>
			<Menu.Portal>
				<Menu.Positioner align="end" sideOffset={4} collisionPadding={8}>
					<Menu.Popup className="min-w-52 rounded-md border bg-popover py-1 text-popover-foreground shadow-dialog outline-none">
						<Menu.Item className={ITEM} onClick={() => onAction("change")}>
							<Pencil aria-hidden />
							Change
						</Menu.Item>
						<Menu.Item className={ITEM} onClick={() => onAction("password")}>
							<KeyRound aria-hidden />
							Temporary password
						</Menu.Item>
						{account.isActive ? (
							<Menu.Item className={ITEM} onClick={() => onAction("block")}>
								<Lock aria-hidden />
								Block
							</Menu.Item>
						) : (
							<Menu.Item className={ITEM} onClick={() => onAction("unblock")}>
								<LockOpen aria-hidden />
								Unblock
							</Menu.Item>
						)}
					</Menu.Popup>
				</Menu.Positioner>
			</Menu.Portal>
		</Menu.Root>
	);
}
