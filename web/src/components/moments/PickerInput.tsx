import { Popover } from "@base-ui/react/popover";
import type { LucideIcon } from "lucide-react";
import { type ComponentProps, type ReactNode, useRef } from "react";
import { Input } from "#/components/ui/input";

type Props = Omit<ComponentProps<"input">, "onChange"> & {
	open: boolean;
	onOpen: (open: boolean) => void;
	onChange: (typed: string) => void;
	icon: LucideIcon;
	/** What the button at the end does. */
	opens: string;
	/** What is in the popup, for a screen reader. */
	popupName: string;
	children: ReactNode;
};

/** A text to type, with a button that opens something to choose from. The arrow down opens it as well. */
export function PickerInput({
	open,
	onOpen,
	onChange,
	icon: Icon,
	opens,
	popupName,
	children,
	...input
}: Props) {
	const frame = useRef<HTMLDivElement>(null);
	const popup = useRef<HTMLDivElement>(null);
	return (
		<Popover.Root open={open} onOpenChange={onOpen}>
			<div ref={frame} className="relative w-full">
				<Input
					{...input}
					autoComplete="off"
					className="pr-9"
					onChange={(event) => onChange(event.target.value)}
					onKeyDown={(event) => {
						if (event.key === "ArrowDown") {
							event.preventDefault();
							onOpen(true);
						}
					}}
				/>
				<Popover.Trigger
					aria-label={opens}
					className="absolute inset-y-0 right-0 grid w-9 place-items-center rounded-r-lg text-muted-foreground hover:text-foreground"
				>
					<Icon className="size-4" aria-hidden />
				</Popover.Trigger>
			</div>
			<Popover.Portal>
				<Popover.Positioner
					anchor={frame}
					align="end"
					sideOffset={4}
					collisionPadding={8}
					className="z-10"
				>
					<Popover.Popup
						ref={popup}
						aria-label={popupName}
						// What is chosen already, or where the keyboard should start.
						initialFocus={() =>
							popup.current?.querySelector<HTMLElement>(
								'td [tabindex="0"], [aria-pressed="true"], [role="group"] button',
							)
						}
						className="grid gap-2 rounded-lg border bg-card p-3 shadow-dialog outline-none"
					>
						{children}
					</Popover.Popup>
				</Popover.Positioner>
			</Popover.Portal>
		</Popover.Root>
	);
}
