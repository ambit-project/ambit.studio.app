import { createFileRoute } from "@tanstack/react-router";
import { AuditPage } from "#/features/audit/AuditPage";
import { auditFilters } from "#/features/audit/auditFilters";

export const Route = createFileRoute("/_app/audit")({
	staticData: { title: "Change history", group: "Administration", permission: "audit.view" },
	validateSearch: auditFilters,
	component: function Audit() {
		const navigate = Route.useNavigate();
		return (
			<AuditPage
				filters={Route.useSearch()}
				onFilter={(change) =>
					navigate({
						search: (before) => ({ ...before, page: undefined, ...change }),
						// One step of the Back button leaves the search, not a letter of the text.
						replace: "record" in change,
					})
				}
			/>
		);
	},
});
