import { Link } from "@tanstack/react-router";
import { Page } from "#/components/layout/Page";
import { buttonVariants } from "#/components/ui/button";

export function NotFoundPage() {
	return (
		<Page title="There is no such page">
			<Link
				to="/"
				className={buttonVariants({ variant: "outline", className: "justify-self-start" })}
			>
				Go to the home page
			</Link>
		</Page>
	);
}
