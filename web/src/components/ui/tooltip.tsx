import { Tooltip as Base } from "@base-ui/react/tooltip";
import type { ReactElement, ReactNode } from "react";

type Props = {
	/** For the eyes. The element itself needs a name for a screen reader. */
	text: ReactNode;
	side?: "top" | "right" | "bottom" | "left";
	disabled?: boolean;
	children: ReactElement;
};

/** A hint for an element that shows only an icon or a shape. */
export function Tooltip({ text, side = "bottom", disabled, children }: Props) {
	return (
		<Base.Root disabled={disabled}>
			<Base.Trigger render={children} />
			<Base.Portal>
				<Base.Positioner side={side} sideOffset={6} collisionPadding={8} className="z-30">
					<Base.Popup className="rounded-md bg-foreground px-2 py-1 text-xs text-background transition-opacity duration-100 data-ending-style:opacity-0 data-instant:duration-0 data-starting-style:opacity-0">
						{text}
					</Base.Popup>
				</Base.Positioner>
			</Base.Portal>
		</Base.Root>
	);
}

/** After the first hint the next ones come at once. */
export const TooltipProvider = Base.Provider;
