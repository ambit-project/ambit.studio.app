import { Link } from "@tanstack/react-router";
import { ArrowRight, type LucideIcon } from "lucide-react";
import type { ReactNode } from "react";
import { Page } from "#/components/layout/Page";
import { Panel } from "#/components/layout/Panel";
import { useCan, useMe } from "#/features/auth/authQueries";
import { BillingNumbers } from "#/features/home/BillingNumbers";
import { DeliveryNumbers } from "#/features/home/DeliveryNumbers";
import { Numbers } from "#/features/home/Numbers";

type Props = {
	/** Where the person may go. */
	pages: { to: string; title: string; icon: LucideIcon }[];
	/** What somebody who works in sales has done today. */
	today: ReactNode;
	/** The desk of somebody who works in sales. */
	sales: ReactNode;
	/** What waits for somebody who works on projects. */
	delivery: ReactNode;
	/** What waits for somebody who makes invoices. */
	billing: ReactNode;
};

export function HomePage({ pages, today, sales, delivery, billing }: Props) {
	const { name } = useMe();
	const sells = useCan("leads.manage");
	const delivers = useCan("projects.manage");
	const invoices = useCan("billing.manage");
	return (
		<Page title={`Hello, ${name}`} beside={sells && today} card={!sells}>
			{sells && (
				<>
					<Numbers />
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
