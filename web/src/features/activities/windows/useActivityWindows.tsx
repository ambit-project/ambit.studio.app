import { useRef, useState } from "react";
import type { About, Activity } from "#/features/activities/activityQueries";
import { ActivityWindow } from "#/features/activities/windows/ActivityWindow";
import { NewActivityWindow } from "#/features/activities/windows/NewActivityWindow";

/** The windows of one page: a new activity, or one that somebody has chosen. */
export function useActivityWindows(about?: About) {
	const [shown, setShown] = useState<{ start?: string; about?: About } | Activity>();
	const opener = useRef<Element>(null);
	const show = (next: NonNullable<typeof shown>) => {
		opener.current = document.activeElement;
		setShown(next);
	};
	const shared = {
		onClose: () => setShown(undefined),
		finalFocus: () =>
			opener.current instanceof HTMLElement && opener.current.isConnected ? opener.current : true,
	};
	return {
		/** The start is like the value of its field. Without one it is soon. */
		plan: (start?: string) => show({ start }),
		/** Something other than what this page is about. */
		planFor: (chosen: About) => show({ about: chosen }),
		open: (activity: Activity) => show(activity),
		element:
			shown &&
			("id" in shown ? (
				<ActivityWindow key={shown.id} activity={shown} {...shared} />
			) : (
				<NewActivityWindow about={shown.about ?? about} start={shown.start} {...shared} />
			)),
	};
}

export type WindowProps = { onClose: () => void; finalFocus: () => HTMLElement | true };
