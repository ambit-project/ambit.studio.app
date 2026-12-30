import { createFileRoute } from "@tanstack/react-router";
import { OfferPage } from "#/features/offers/OfferPage";

export const Route = createFileRoute("/_app/offers/$offerId")({
	staticData: {
		title: "Offer",
		group: "Sales",
		parent: { to: "/offers", title: "Offers" },
		permission: "crm.view",
	},
	component: function Offer() {
		const { offerId } = Route.useParams();
		// Another offer starts from the beginning, with no window left open.
		return <OfferPage key={offerId} id={offerId} />;
	},
});
