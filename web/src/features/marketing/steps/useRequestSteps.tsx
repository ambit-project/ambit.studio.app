import { useState } from "react";
import type { MarketingRequestsRow } from "#/api/generated/marketing/models";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import {
	ChangeRequestDialog,
	ReturnRequestDialog,
	SubmitRequestDialog,
} from "#/features/marketing/forms/RequestDialogs";
import { type SimpleStep, useTakeStep } from "#/features/marketing/requestQueries";
import type { Step } from "#/features/marketing/requests";

const RESULTS: Record<SimpleStep, string> = {
	take: "assigned to you",
	accept: "done",
	cancel: "cancelled",
};

/** Moves a request through its states. What cannot be undone, or takes work from somebody, asks first. */
export function useRequestSteps(request: MarketingRequestsRow | undefined) {
	const simple = useTakeStep();
	const [asked, setAsked] = useState<Step>();
	const close = () => setAsked(undefined);
	const move = (step: SimpleStep) => request && simple.mutate({ request, step });
	const confirm = (step: SimpleStep) => () => {
		close();
		move(step);
	};
	return {
		busy: simple.isPending,
		take: (step: Step) => {
			simple.reset();
			if (step === "take" && !request?.assigneeId) {
				move(step);
			} else {
				setAsked(step);
			}
		},
		/** What came out of it. Belongs at the top of the page. */
		message: (
			<>
				{simple.error && <ErrorAlert error={simple.error} />}
				<p role="status" className="sr-only">
					{simple.isSuccess &&
						`${simple.variables.request.title}: ${RESULTS[simple.variables.step]}`}
				</p>
			</>
		),
		windows: request && (
			<>
				<ConfirmDialog
					open={asked === "take"}
					title={`Take over ${request.title}?`}
					keep="Leave it"
					confirm="Take over"
					ordinary
					onKeep={close}
					onConfirm={confirm("take")}
				>
					{request.assigneeName ?? "Somebody"} works on it now, and will not be able to send it for
					review any more.
				</ConfirmDialog>
				<ConfirmDialog
					open={asked === "accept"}
					title={`Accept ${request.title}?`}
					keep="Not yet"
					confirm="Accept"
					ordinary
					onKeep={close}
					onConfirm={confirm("accept")}
				>
					The request will be done, and closed for good.
				</ConfirmDialog>
				<ConfirmDialog
					open={asked === "cancel"}
					title={`Cancel ${request.title}?`}
					keep="Keep the request"
					confirm="Cancel request"
					onKeep={close}
					onConfirm={confirm("cancel")}
				>
					The request will be closed for good.
				</ConfirmDialog>
				{asked === "change" && <ChangeRequestDialog request={request} onClose={close} />}
				{asked === "submit" && <SubmitRequestDialog request={request} onClose={close} />}
				{asked === "return" && <ReturnRequestDialog request={request} onClose={close} />}
			</>
		),
	};
}
