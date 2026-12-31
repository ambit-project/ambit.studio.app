import { useState } from "react";
import type { PresalesProspectsRow } from "#/api/generated/presales/models";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import {
	AssignProspectDialog,
	AttachProspectDialog,
	ChangeProspectDialog,
	ConvertProspectDialog,
	RejectProspectDialog,
} from "#/features/prospects/forms/ProspectDialogs";
import { type SimpleStep, useSimpleStep } from "#/features/prospects/prospectQueries";
import type { Step } from "#/features/prospects/prospects";

const RESULTS: Record<SimpleStep, string> = {
	take: "taken by you",
	release: "free again",
	restore: "free again",
};

const WINDOWS = {
	change: ChangeProspectDialog,
	assign: AssignProspectDialog,
	reject: RejectProspectDialog,
	attach: AttachProspectDialog,
	convert: ConvertProspectDialog,
};

const isSimple = (step: Step): step is SimpleStep => step in RESULTS;

/** Moves a prospect through its states. Every step but the last one can be undone, so nothing asks first. */
export function useProspectSteps(prospect: PresalesProspectsRow | undefined) {
	const simple = useSimpleStep();
	const [asked, setAsked] = useState<keyof typeof WINDOWS>();
	const Window = asked && WINDOWS[asked];
	return {
		busy: simple.isPending,
		take: (step: Step) => {
			simple.reset();
			if (!isSimple(step)) {
				setAsked(step);
			} else if (prospect) {
				simple.mutate({ prospect, step });
			}
		},
		/** What came out of it. Belongs at the top of the page. */
		message: (
			<>
				{simple.error && <ErrorAlert error={simple.error} />}
				<p role="status" className="sr-only">
					{simple.isSuccess &&
						`${simple.variables.prospect.name}: ${RESULTS[simple.variables.step]}`}
				</p>
			</>
		),
		windows: prospect && Window && (
			<Window prospect={prospect} onClose={() => setAsked(undefined)} />
		),
	};
}
