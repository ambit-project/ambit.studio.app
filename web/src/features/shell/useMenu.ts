import { useRouter } from "@tanstack/react-router";
import {
	Activity,
	Banknote,
	Building2,
	CalendarClock,
	CalendarDays,
	ChartColumn,
	Cog,
	Contact,
	FileClock,
	FileText,
	FolderKanban,
	Handshake,
	Headset,
	House,
	KeyRound,
	type LucideIcon,
	Megaphone,
	Radar,
	ReceiptText,
	Scale,
	UserCog,
} from "lucide-react";
import { useMe } from "#/features/auth/authQueries";

/** The order of the menu. Titles, groups and permissions come from the routes. */
const PAGES = [
	{ to: "/", route: "/_app/", icon: House },
	{ to: "/sales-desk", route: "/_app/sales-desk", icon: Headset },
	{ to: "/prospects", route: "/_app/prospects/", icon: Radar },
	{ to: "/companies", route: "/_app/companies/", icon: Building2 },
	{ to: "/leads", route: "/_app/leads/", icon: Handshake },
	{ to: "/offers", route: "/_app/offers/", icon: FileText },
	{ to: "/calendar", route: "/_app/calendar", icon: CalendarDays },
	{ to: "/sales-report", route: "/_app/sales-report", icon: ChartColumn },
	{ to: "/sales-activity", route: "/_app/sales-activity", icon: Activity },
	{ to: "/marketing", route: "/_app/marketing/", icon: Megaphone },
	{ to: "/projects", route: "/_app/projects/", icon: FolderKanban },
	{ to: "/renewals", route: "/_app/renewals", icon: CalendarClock },
	{ to: "/clients", route: "/_app/clients", icon: Contact },
	{ to: "/to-invoice", route: "/_app/to-invoice", icon: FileClock },
	{ to: "/invoices", route: "/_app/invoices/", icon: ReceiptText },
	{ to: "/payments", route: "/_app/payments", icon: Banknote },
	{ to: "/receivables", route: "/_app/receivables/", icon: Scale },
	{ to: "/accounts", route: "/_app/accounts", icon: UserCog },
	{ to: "/api-keys", route: "/_app/api-keys", icon: KeyRound },
	{ to: "/background-tasks", route: "/_app/background-tasks", icon: Cog },
] as const;

export type MenuPage = {
	to: (typeof PAGES)[number]["to"];
	icon: LucideIcon;
	title: string;
	/** Otherwise the page says which permission is missing. */
	allowed: boolean;
};
export type MenuGroup = { name: string | undefined; pages: MenuPage[] };

/** All pages in groups, also those this person may not open, so everybody sees what the system has. */
export function useMenu(): MenuGroup[] {
	const { permissions } = useMe();
	const { routesById } = useRouter();
	const groups: MenuGroup[] = [];
	for (const { route, ...page } of PAGES) {
		const { title = page.to, group, permission } = routesById[route].options.staticData ?? {};
		let last = groups.at(-1);
		if (!last || last.name !== group) {
			last = { name: group, pages: [] };
			groups.push(last);
		}
		last.pages.push({
			...page,
			title,
			allowed: !permission || permissions.includes(permission),
		});
	}
	return groups;
}
