import { createFileRoute } from "@tanstack/react-router";
import { TodayCount } from "#/features/actions/TodayCount";
import { LateClients } from "#/features/billing/receivables/LateClients";
import { HomePage } from "#/features/home/HomePage";
import { homeFilters } from "#/features/home/homeFilters";
import { MyProjects } from "#/features/projects/list/MyProjects";
import { SoonRenewals } from "#/features/projects/renewals/SoonRenewals";
import { useMenu } from "#/features/shell/useMenu";
import { SalesDesk } from "#/routes/_app/-SalesDesk";

export const Route = createFileRoute("/_app/")({
	staticData: { title: "Home" },
	validateSearch: homeFilters,
	component: function Home() {
		const navigate = Route.useNavigate();
		const pages = useMenu()
			.flatMap((group) => group.pages)
			.filter(({ to, allowed }) => allowed && to !== "/");
		return (
			<HomePage
				pages={pages}
				today={<TodayCount />}
				sales={
					<SalesDesk
						filters={Route.useSearch()}
						onFilter={(change) =>
							navigate({ search: (before) => ({ ...before, ...change }), resetScroll: false })
						}
					/>
				}
				delivery={
					<>
						<SoonRenewals />
						<MyProjects />
					</>
				}
				billing={<LateClients />}
			/>
		);
	},
});
