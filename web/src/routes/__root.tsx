import type { QueryClient } from "@tanstack/react-query";
import { createRootRouteWithContext, HeadContent, Outlet } from "@tanstack/react-router";
import { FailurePage } from "#/components/layout/FailurePage";
import { NotFoundPage } from "#/components/layout/NotFoundPage";
import { useApplyTheme } from "#/components/theme/useTheme";
import "#/features/shell/staticData";

export const Route = createRootRouteWithContext<{ queryClient: QueryClient }>()({
	head: ({ matches }) => {
		const title = matches.at(-1)?.staticData.title;
		return { meta: [{ title: title ? `${title} – Studio` : "Studio" }] };
	},
	component: function Root() {
		useApplyTheme();
		return (
			<>
				<HeadContent />
				<Outlet />
			</>
		);
	},
	notFoundComponent: NotFoundPage,
	errorComponent: FailurePage,
});
