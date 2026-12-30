import { useRouter } from "@tanstack/react-router";
import {
	Building2,
	CalendarDays,
	ChartColumn,
	FolderKanban,
	Handshake,
	House,
	type LucideIcon,
	UserCog,
} from "lucide-react";
import { useMe } from "#/features/auth/authQueries";

/** The order of the menu. Titles, groups and permissions come from the routes. */
const PAGES = [
	{ to: "/", route: "/_app/", icon: House },
	{ to: "/companies", route: "/_app/companies/", icon: Building2 },
	{ to: "/leads", route: "/_app/leads/", icon: Handshake },
	{ to: "/calendar", route: "/_app/calendar", icon: CalendarDays },
	{ to: "/sales-report", route: "/_app/sales-report", icon: ChartColumn },
	{ to: "/projects", route: "/_app/projects/", icon: FolderKanban },
	{ to: "/accounts", route: "/_app/accounts", icon: UserCog },
] as const;

export type MenuPage = { to: (typeof PAGES)[number]["to"]; icon: LucideIcon; title: string };
export type MenuGroup = { name: string | undefined; pages: MenuPage[] };

/** Pages this person may open, in groups. A group without pages is left out. */
export function useMenu(): MenuGroup[] {
	const { permissions } = useMe();
	const { routesById } = useRouter();
	const groups: MenuGroup[] = [];
	for (const { route, ...page } of PAGES) {
		const { title = page.to, group, permission } = routesById[route].options.staticData ?? {};
		if (permission && !permissions.includes(permission)) {
			continue;
		}
		let last = groups.at(-1);
		if (!last || last.name !== group) {
			last = { name: group, pages: [] };
			groups.push(last);
		}
		last.pages.push({ ...page, title });
	}
	return groups;
}
