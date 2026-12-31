import type { Permission } from "#/features/auth/permissions";

declare module "@tanstack/react-router" {
	/** What a route says about itself. The menu, the path and the access check all read it from here. */
	interface StaticDataRouteOption {
		title?: string;
		/** Group of the menu. */
		group?: string;
		/** The list to which a page of one thing belongs. */
		parent?: {
			to:
				| "/accounts"
				| "/companies"
				| "/invoices"
				| "/leads"
				| "/marketing"
				| "/offers"
				| "/projects"
				| "/prospects"
				| "/receivables";
			title: string;
		};
		/** Without it every signed-in person may open the page. */
		permission?: Permission;
	}
}
