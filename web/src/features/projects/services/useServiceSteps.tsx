import { useState } from "react";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { SuccessAlert } from "#/components/messages/SuccessAlert";
import { dayText } from "#/components/moments/days";
import {
	type ServiceStep,
	type SteppedService,
	useServiceStep,
} from "#/features/projects/services/serviceQueries";
import { renewedUntil } from "#/features/projects/services/services";

/** Renews, finishes and cancels services, the same on every page. Each step asks first, because none can be taken back. */
export function useServiceSteps() {
	const step = useServiceStep();
	const [asked, setAsked] = useState<{ service: SteppedService; step: ServiceStep }>();
	const close = () => setAsked(undefined);
	const question = asked && questionOf(asked.step, asked.service);
	return {
		take: (service: SteppedService, to: ServiceStep) => {
			step.reset();
			setAsked({ service, step: to });
		},
		/** What came out of it. Belongs above the services. */
		message: step.error ? (
			<ErrorAlert error={step.error} />
		) : step.isSuccess ? (
			<SuccessAlert>{resultOf(step.variables.step, step.variables.service)}</SuccessAlert>
		) : undefined,
		windows: (
			<ConfirmDialog
				open={question !== undefined}
				title={question?.title ?? ""}
				keep="Not now"
				confirm={question?.confirm ?? ""}
				ordinary={asked?.step !== "cancel"}
				onKeep={close}
				onConfirm={() => {
					close();
					if (asked) {
						step.mutate(asked);
					}
				}}
			>
				{question?.text}
			</ConfirmDialog>
		),
	};
}

function resultOf(step: ServiceStep, { name, renewsOn, billing }: SteppedService) {
	switch (step) {
		case "renew":
			return `${name} is paid for until ${renewsOn && dayText(renewedUntil(renewsOn, billing))}.`;
		case "finish":
			return `${name} is finished.`;
		case "cancel":
			return `${name} is cancelled.`;
	}
}

function questionOf(step: ServiceStep, { name, renewsOn, billing }: SteppedService) {
	switch (step) {
		case "renew":
			return {
				title: `Renew ${name}?`,
				confirm: "Renew",
				text: renewsOn && `It will be paid for until ${dayText(renewedUntil(renewsOn, billing))}.`,
			};
		case "finish":
			return {
				title: `Is ${name} finished?`,
				confirm: "Finish",
				text: "A finished service cannot be changed any more.",
			};
		case "cancel":
			return {
				title: `Cancel ${name}?`,
				confirm: "Cancel service",
				text: "The service will end and cannot be started again.",
			};
	}
}
