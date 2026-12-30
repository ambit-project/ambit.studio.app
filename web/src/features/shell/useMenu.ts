import { useRouter } from "@tanstack/react-router";
import { House, type LucideIcon, UserCog } from "lucide-react";
import { useMe } from "#/features/auth/authQueries";

/** The order of the menu. Titles, groups and permissions come from the routes. */
const PAGES = [
	{ to: "/", icon: House },
	{ to: "/accounts", icon: UserCog },
] as const;

export type MenuPage = { to: (typeof PAGES)[number]["to"]; icon: LucideIcon; title: string };
export type MenuGroup = { name: string | undefined; pages: MenuPage[] };

/** Pages this person may open, in groups. A group without pages is left out. */
export function useMenu(): MenuGroup[] {
	const { permissions } = useMe();
	const { routesByPath } = useRouter();
	const groups: MenuGroup[] = [];
	for (const page of PAGES) {
		const { title = page.to, group, permission } = routesByPath[page.to].options.staticData ?? {};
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
