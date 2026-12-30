import { Link } from "@tanstack/react-router";
import { LockKeyhole } from "lucide-react";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { buttonVariants } from "#/components/ui/button";
import { PERMISSIONS, type Permission } from "#/features/auth/permissions";
import { ROLES } from "#/features/auth/roles";

/** Says which permission is missing, so a person knows what to ask for. */
export function NoAccessPage({ permission }: { permission: Permission }) {
	const { name, roles } = PERMISSIONS[permission];
	return (
		<Page
			title="You have no access to this page"
			before={<LockKeyhole className="size-6 text-muted-foreground" aria-hidden />}
			card
		>
			<Panel>
				<dl className="grid gap-3 sm:grid-cols-[11rem_1fr]">
					<dt className="text-muted-foreground">Missing permission</dt>
					<dd>
						<span className="font-semibold">{name}</span>{" "}
						<code className="font-mono text-xs text-muted-foreground">{permission}</code>
					</dd>
					<dt className="text-muted-foreground">Roles that have it</dt>
					<dd>{roles.map((role) => ROLES[role].name).join(", ")}</dd>
				</dl>
			</Panel>
			<p>If you need this page for work, ask an administrator for one of these roles.</p>
			<Link
				to="/"
				className={buttonVariants({ variant: "outline", className: "justify-self-start" })}
			>
				Go to the home page
			</Link>
		</Page>
	);
}
