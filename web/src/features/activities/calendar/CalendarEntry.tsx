import { cn } from "cn";
import { Check, TriangleAlert } from "lucide-react";
import { time } from "#/components/data/dates";
import type { Activity } from "#/features/activities/activityQueries";
import { isOverdue } from "#/features/activities/isOverdue";
import { kindOf } from "#/features/activities/kinds";

type Props = {
	activity: Activity;
	/** With the company and the person, where there is room for them. */
	full: boolean;
	onOpen: (activity: Activity) => void;
};

export function CalendarEntry({ activity, full, onOpen }: Props) {
	const { kind, title, startsAt, endsAt, doneAt, companyName, assigneeName } = activity;
	const late = isOverdue(activity);
	const { name, icon } = kindOf(kind);
	const Icon = doneAt ? Check : late ? TriangleAlert : icon;
	return (
		<button
			type="button"
			title={full ? undefined : title}
			onClick={() => onOpen(activity)}
			className={cn(
				"grid w-full rounded-md border bg-card px-1.5 py-0.5 text-left text-xs hover:border-line hover:bg-accent",
				late && "text-warning-strong",
				doneAt && "border-transparent bg-transparent text-muted-foreground",
			)}
		>
			<span className="flex min-w-0 items-center gap-1">
				<Icon className="size-3.5 shrink-0" aria-hidden />
				<span className="shrink-0 font-mono">
					{time(startsAt)}
					{full && endsAt && `–${time(endsAt)}`}
				</span>
				{!full && <span className="truncate">{title}</span>}
			</span>
			{full && (
				<>
					<span className="font-medium wrap-anywhere">{title}</span>
					{companyName && <span className="wrap-anywhere">{companyName}</span>}
					<span className="wrap-anywhere text-muted-foreground">{assigneeName}</span>
				</>
			)}
			<span className="sr-only">
				{name}
				{doneAt ? ", done" : late && ", overdue"}
			</span>
		</button>
	);
}
