import { Dialog } from "@base-ui/react/dialog";
import { useQuery } from "@tanstack/react-query";
import { Link, type LinkProps } from "@tanstack/react-router";
import { Bell, ChevronRight } from "lucide-react";
import { useState } from "react";
import { errorText } from "#/api/ApiError";
import {
	billingDashboardQuery,
	dashboardQuery,
	deliveryDashboardQuery,
} from "#/api/dashboardQueries";
import { DialogHeader } from "#/components/forms/FormDialog";
import { Button } from "#/components/ui/button";
import { useCan, useMe } from "#/features/auth/authQueries";

type Notice = Pick<LinkProps, "to" | "search"> & { name: string; hint: string; count: number };

/** What is late or forgotten, in a drawer on the right. The same numbers as on the home page, so nothing has to be marked as read. */
export function Notices() {
	const [open, setOpen] = useState(false);
	const { notices, error } = useNotices();
	return (
		<Dialog.Root open={open} onOpenChange={setOpen}>
			<Dialog.Trigger
				render={
					<Button
						variant="ghost"
						size="icon"
						className="relative text-muted-foreground"
						aria-label={notices.length > 0 ? "Notifications, something is late" : "Notifications"}
					/>
				}
			>
				<Bell aria-hidden />
				{notices.length > 0 && (
					<span
						className="absolute top-1.5 right-1.5 size-2 rounded-full border-2 border-background bg-danger"
						aria-hidden
					/>
				)}
			</Dialog.Trigger>
			<Dialog.Portal>
				<Dialog.Backdrop className="fixed inset-0 z-20 bg-overlay transition-opacity duration-200 data-ending-style:opacity-0 data-starting-style:opacity-0" />
				<Dialog.Popup className="fixed inset-y-0 right-0 z-20 flex w-full max-w-96 flex-col border-l bg-popover shadow-dialog outline-none transition-transform duration-200 data-ending-style:translate-x-full data-starting-style:translate-x-full">
					<DialogHeader title="Notifications" />
					<div className="min-h-0 flex-1 overflow-y-auto p-2">
						{error && (
							<p role="alert" className="px-3 py-3 text-destructive">
								{errorText(error)}
							</p>
						)}
						{!error && notices.length === 0 && (
							<p className="px-3 py-10 text-center text-muted-foreground">Nothing is late.</p>
						)}
						<ul aria-label="Notifications" className="empty:hidden">
							{notices.map(({ name, hint, count, ...link }) => (
								<li key={name}>
									<Link
										{...link}
										onClick={() => setOpen(false)}
										className="flex items-center gap-3 rounded-md px-3 py-3 hover:bg-accent"
									>
										<span className="grid h-8 min-w-8 place-items-center rounded-md border border-warning-line bg-warning-soft px-1.5 font-mono text-xs font-medium text-warning-strong">
											{count}
										</span>
										<span className="min-w-0 flex-1">
											<span className="block font-medium">{name}</span>
											<span className="block text-xs text-muted-foreground">{hint}</span>
										</span>
										<ChevronRight className="size-4 text-muted-foreground" aria-hidden />
									</Link>
								</li>
							))}
						</ul>
					</div>
				</Dialog.Popup>
			</Dialog.Portal>
		</Dialog.Root>
	);
}

function useNotices() {
	const { id } = useMe();
	const seesAll = useCan("leads.all");
	const sales = useQuery({ ...dashboardQuery, enabled: useCan("leads.manage") });
	const delivery = useQuery({ ...deliveryDashboardQuery, enabled: useCan("projects.manage") });
	const billing = useQuery({ ...billingDashboardQuery, enabled: useCan("billing.manage") });
	const all: (Omit<Notice, "count"> & { count: number | null | undefined })[] = [
		{
			name: "Overdue tasks",
			hint: "They were planned for an earlier time.",
			count: sales.data?.overdueCount,
			to: "/calendar",
			search: seesAll ? { person: id } : {},
		},
		{
			name: "Leads without a next step",
			hint: "Nobody plans to do anything about them.",
			count: sales.data?.leadsWithoutNextStepCount,
			to: "/leads",
			search: { view: "list", sort: "nextStepAt", desc: true },
		},
		{
			name: "Projects past their end",
			hint: "Your open projects that should be finished.",
			count: delivery.data?.lateProjectsCount,
			to: "/projects",
			search: { manager: id, status: "open", sort: "endsOn" },
		},
		{
			name: "Overdue renewals",
			hint: "Services that should be renewed already.",
			count: delivery.data?.overdueRenewalsCount,
			to: "/renewals",
			search: { days: 14 },
		},
		{
			name: "Overdue invoices",
			hint: "The day of payment has passed.",
			count: billing.data?.reduce((sum, { overdueCount }) => sum + (overdueCount ?? 0), 0),
			to: "/invoices",
			search: { status: "overdue", sort: "dueOn" },
		},
	];
	return {
		notices: all.filter((notice): notice is Notice => (notice.count ?? 0) > 0),
		error: sales.error ?? delivery.error ?? billing.error,
	};
}
