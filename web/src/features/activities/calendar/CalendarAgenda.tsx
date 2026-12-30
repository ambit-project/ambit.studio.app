import { Plus } from "lucide-react";
import { dayKey } from "#/components/data/dates";
import { Button } from "#/components/ui/button";
import type { Activity } from "#/features/activities/activityQueries";
import { CalendarEntry } from "#/features/activities/calendar/CalendarEntry";
import { wholeDay } from "#/features/activities/calendar/days";

type Props = {
	activities: Map<string, Activity[]>;
	onOpen: (activity: Activity) => void;
	onPlan: ((day: string) => void) | undefined;
};

/** The same on a phone: only today and the days on which something happens. */
export function CalendarAgenda({ activities, onOpen, onPlan }: Props) {
	const today = dayKey(new Date());
	const days = [...activities].filter(([day, items]) => items.length > 0 || day === today);
	return (
		<div className="grid gap-4 p-4 md:hidden">
			{days.length === 0 && <p>Nothing is planned.</p>}
			{days.map(([day, items]) => (
				<section key={day} aria-label={wholeDay(day)} className="grid gap-1.5">
					<div className="flex min-h-10 items-center justify-between gap-2 border-b">
						<h2 className="text-base">
							{wholeDay(day)}
							{day === today && <span className="font-normal text-muted-foreground"> (today)</span>}
						</h2>
						{onPlan && (
							<Button
								variant="ghost"
								size="icon-lg"
								className="size-10"
								aria-label={`Plan something on ${wholeDay(day)}`}
								onClick={() => onPlan(day)}
							>
								<Plus aria-hidden />
							</Button>
						)}
					</div>
					{items.length === 0 ? (
						<p className="text-muted-foreground">Nothing is planned.</p>
					) : (
						<ul className="grid gap-1.5">
							{items.map((activity) => (
								<li key={activity.id}>
									<CalendarEntry activity={activity} full onOpen={onOpen} />
								</li>
							))}
						</ul>
					)}
				</section>
			))}
		</div>
	);
}
