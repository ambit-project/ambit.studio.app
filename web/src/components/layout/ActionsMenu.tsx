import { Menu } from "@base-ui/react/menu";
import { Ellipsis, type LucideIcon } from "lucide-react";
import { Button } from "#/components/ui/button";

export type Action = { name: string; icon: LucideIcon; onChoose: () => void };

/** What can be done with one row. */
export function ActionsMenu({ label, actions }: { label: string; actions: Action[] }) {
	return (
		<Menu.Root>
			<Menu.Trigger
				render={
					<Button variant="ghost" size="icon-sm" className="max-md:size-10" aria-label={label} />
				}
			>
				<Ellipsis aria-hidden />
			</Menu.Trigger>
			<Menu.Portal>
				<Menu.Positioner align="end" sideOffset={4} collisionPadding={8}>
					<Menu.Popup className="min-w-52 rounded-md border bg-popover py-1 text-popover-foreground shadow-dialog outline-none">
						{actions.map(({ name, icon: Icon, onChoose }) => (
							<Menu.Item
								key={name}
								onClick={onChoose}
								className="flex h-10 w-full items-center gap-2.5 px-3.5 outline-none data-highlighted:bg-accent md:h-8.5"
							>
								<Icon className="size-4" aria-hidden />
								{name}
							</Menu.Item>
						))}
					</Menu.Popup>
				</Menu.Positioner>
			</Menu.Portal>
		</Menu.Root>
	);
}
