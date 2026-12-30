import { Link } from "@tanstack/react-router";
import { Page } from "#/components/layout/Page";
import { buttonVariants } from "#/components/ui/button";

export function NoAccessPage() {
	return (
		<Page title="You have no access to this page">
			<p>Your roles do not include it. If you need it for work, ask an administrator.</p>
			<Link
				to="/"
				className={buttonVariants({ variant: "outline", className: "justify-self-start" })}
			>
				Go to the home page
			</Link>
		</Page>
	);
}
