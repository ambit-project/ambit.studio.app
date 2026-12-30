import { Link } from "@tanstack/react-router";
import { ArrowRight } from "lucide-react";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { useMe } from "#/features/auth/authQueries";
import { useMenu } from "#/features/shell/useMenu";

export function HomePage() {
	const { name } = useMe();
	const pages = useMenu()
		.flatMap((group) => group.pages)
		.filter(({ to }) => to !== "/");
	return (
		<Page title={`Hello, ${name}`} card>
			{pages.length === 0 ? (
				<Panel>
					<p>There is no page for your role yet.</p>
				</Panel>
			) : (
				<ul className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
					{pages.map(({ to, title, icon: Icon }) => (
						<li key={to}>
							<Link
								to={to}
								className="flex items-center gap-3 rounded-lg border bg-card px-4 py-3.5 font-semibold hover:border-line hover:bg-accent"
							>
								<Icon className="size-4.5" aria-hidden />
								<span className="flex-1">{title}</span>
								<ArrowRight className="size-4 text-muted-foreground" aria-hidden />
							</Link>
						</li>
					))}
				</ul>
			)}
		</Page>
	);
}
