import { Menu } from "@base-ui/react/menu";
import { Ellipsis, type LucideIcon } from "lucide-react";
import { Button } from "#/components/ui/button";
import { MENU, MENU_ITEM } from "#/components/ui/menu";

export type Action = { name: string; icon: LucideIcon; onChoose: () => void };

/** What can be done with one row. */
export function ActionsMenu({ label, actions }: { label: string; actions: Action[] }) {
	return (
		<Menu.Root>
			<Menu.Trigger
				render={
					<Button
						variant="ghost"
						size="icon-sm"
						className="text-muted-foreground max-md:size-10"
						aria-label={label}
					/>
				}
			>
				<Ellipsis aria-hidden />
			</Menu.Trigger>
			<Menu.Portal>
				<Menu.Positioner align="end" sideOffset={4} collisionPadding={8} className="z-20">
					<Menu.Popup className={MENU}>
						{actions.map(({ name, icon: Icon, onChoose }) => (
							<Menu.Item key={name} onClick={onChoose} className={MENU_ITEM}>
								<Icon aria-hidden />
								{name}
							</Menu.Item>
						))}
					</Menu.Popup>
				</Menu.Positioner>
			</Menu.Portal>
		</Menu.Root>
	);
}
