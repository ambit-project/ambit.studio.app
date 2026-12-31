import { cn } from "cn";
import { Check, TriangleAlert } from "lucide-react";
import { useRef, useState } from "react";
import type { CrmActivitiesRow } from "#/api/generated/crm/models";
import { dayAndTime } from "#/components/data/dates";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { Button } from "#/components/ui/button";
import { type Activity, asksHow, useCompleteActivity } from "#/features/activities/activityQueries";
import { isOverdue } from "#/features/activities/isOverdue";
import { kindOf } from "#/features/activities/kinds";
import { DoneWindow } from "#/features/activities/windows/DoneWindow";
import { useCan } from "#/features/auth/authQueries";

type Props = {
	label: string;
	activities: CrmActivitiesRow[];
	onOpen: (activity: Activity) => void;
	/** Not on the page of the company or of its lead. */
	withCompany?: boolean;
	/** All are of the person who looks, so the name would only take room. */
	mine?: boolean;
};

/** What is open can be marked as done at once. The rest is in the window of the activity. */
export function ActivityList({ label, activities, onOpen, withCompany, mine }: Props) {
	const complete = useCompleteActivity();
	const canManage = useCan("leads.manage");
	const list = useRef<HTMLUListElement>(null);
	const [asked, setAsked] = useState<CrmActivitiesRow>();
	const [done, setDone] = useState<string>();
	return (
		<>
			{complete.error && <ErrorAlert error={complete.error} />}
			<p role="status" className="sr-only">
				{done && `${done} is done.`}
			</p>
			<ul ref={list} aria-label={label} tabIndex={-1} className="grid outline-none">
				{activities.map((activity) => {
					const { id, kind, title, startsAt, doneAt, companyName, assigneeName } = activity;
					const { name, icon: Icon } = kindOf(kind);
					const late = isOverdue(activity);
					return (
						<li
							key={id}
							className="flex items-start gap-2 border-b sm:items-center py-2 first:pt-0 last:border-b-0 last:pb-0"
						>
							<Icon
								className="mt-1 size-4 sm:mt-0 shrink-0 text-muted-foreground"
								aria-label={name}
							/>
							<div className="flex min-w-0 flex-1 flex-wrap items-baseline gap-x-3">
								<button
									type="button"
									onClick={() => onOpen(activity)}
									className="text-left font-medium wrap-anywhere text-foreground underline-offset-4 hover:underline"
								>
									{title}
								</button>
								{withCompany && companyName && <span className="wrap-anywhere">{companyName}</span>}
								{!mine && <span className="text-muted-foreground">{assigneeName}</span>}
								<span
									className={cn(
										"flex items-center gap-1 sm:ml-auto",
										late ? "text-warning-strong" : "text-muted-foreground",
									)}
								>
									{late && <TriangleAlert className="size-3.5" aria-label="Overdue" />}
									<time dateTime={startsAt} className="font-mono text-xs whitespace-nowrap">
										{dayAndTime(startsAt)}
									</time>
								</span>
							</div>
							{canManage && !doneAt && (
								<Button
									variant="outline"
									size="sm"
									className="max-md:h-10"
									aria-label={`Done: ${title}`}
									disabled={complete.isPending}
									focusableWhenDisabled
									onClick={() => {
										if (asksHow(activity)) {
											setAsked(activity);
										} else {
											complete.mutate(activity, {
												onSuccess: () => {
													setDone(title);
													// The button goes away together with the row.
													list.current?.focus();
												},
											});
										}
									}}
								>
									<Check aria-hidden />
									Done
								</Button>
							)}
						</li>
					);
				})}
			</ul>
			{asked && (
				<DoneWindow
					activity={asked}
					onDone={() => setDone(asked.title)}
					onClose={() => setAsked(undefined)}
					finalFocus={() => list.current ?? true}
				/>
			)}
		</>
	);
}
