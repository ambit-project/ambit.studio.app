/** The look of menus. */
const POPUP =
	"rounded-lg border bg-popover text-popover-foreground shadow-dialog outline-none transition-opacity duration-100 data-ending-style:opacity-0 data-starting-style:opacity-0";

export const MENU = `${POPUP} min-w-48 p-1`;

export const MENU_ITEM =
	"flex h-10 w-full cursor-default items-center gap-2.5 rounded-md px-2 outline-none select-none data-disabled:text-muted-foreground data-highlighted:bg-accent md:h-8 [&_svg]:size-4 [&_svg]:shrink-0 [&_svg]:text-muted-foreground";

export const MENU_LINE = "-mx-1 my-1 h-px bg-border";

export const MENU_LABEL = "px-2 py-1.5 text-xs font-medium text-muted-foreground";
