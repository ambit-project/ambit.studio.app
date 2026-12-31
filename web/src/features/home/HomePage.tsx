import { Link } from "@tanstack/react-router";
import { ArrowRight, type LucideIcon } from "lucide-react";
import type { ReactNode } from "react";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { useCan, useMe } from "#/features/auth/authQueries";
import { BillingNumbers } from "#/features/home/BillingNumbers";
import { DeliveryNumbers } from "#/features/home/DeliveryNumbers";
import { Numbers } from "#/features/home/Numbers";
import { YearFigures } from "#/features/home/YearFigures";

type Props = {
	/** Where the person may go. */
	pages: { to: string; title: string; icon: LucideIcon }[];
	/** What waits for somebody who works in sales. */
	sales: ReactNode;
	/** What waits for somebody who works on projects. */
	delivery: ReactNode;
	/** What waits for somebody who makes invoices. */
	billing: ReactNode;
};

const TODAY = new Intl.DateTimeFormat("en-GB", {
	weekday: "long",
	day: "numeric",
	month: "long",
	year: "numeric",
});

export function HomePage({ pages, sales, delivery, billing }: Props) {
	const { name } = useMe();
	const sells = useCan("leads.manage");
	const delivers = useCan("projects.manage");
	const invoices = useCan("billing.manage");
	return (
		<Page title={`Hello, ${name}`} description={TODAY.format(new Date())} narrow>
			{sells && (
				<>
					<Numbers />
					<YearFigures />
					{sales}
				</>
			)}
			{delivers && (
				<>
					<DeliveryNumbers />
					{delivery}
				</>
			)}
			{invoices && (
				<>
					<BillingNumbers />
					{billing}
				</>
			)}
			{sells || delivers || invoices ? null : pages.length === 0 ? (
				<Panel>
					<p>There is no page for your role yet.</p>
				</Panel>
			) : (
				<ul className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
					{pages.map(({ to, title, icon: Icon }) => (
						<li key={to}>
							<Link
								to={to}
								className="flex items-center gap-3 rounded-lg border bg-card px-4 py-3.5 font-medium hover:bg-accent"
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
