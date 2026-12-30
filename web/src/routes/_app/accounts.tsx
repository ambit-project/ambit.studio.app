import { createFileRoute } from "@tanstack/react-router";
import { z } from "zod";
import { AccountsPage } from "#/features/accounts/AccountsPage";

const filters = z.object({
	search: z.string().optional().catch(undefined),
	status: z.enum(["active", "blocked"]).optional().catch(undefined),
});

export const Route = createFileRoute("/_app/accounts")({
	staticData: { title: "Accounts", group: "Administration", permission: "accounts.manage" },
	validateSearch: filters,
	component: function Accounts() {
		const navigate = Route.useNavigate();
		return (
			<AccountsPage
				filters={Route.useSearch()}
				// One step of the Back button leaves the list, not a letter of the text.
				onFilter={(change) =>
					navigate({ search: (before) => ({ ...before, ...change }), replace: true })
				}
			/>
		);
	},
});
