import { CircleCheck, CircleX, Pause, Play } from "lucide-react";
import type { DeliveryProjectsRow } from "#/api/generated/delivery/models";
import { Button } from "#/components/ui/button";
import type { Status } from "#/features/projects/statuses";

type Props = { project: DeliveryProjectsRow; busy: boolean; onStep: (status: Status) => void };

/** Where the project can go from here. A closed one goes nowhere. */
export function ProjectActions({ project: { status }, busy, onStep }: Props) {
	const shared = { disabled: busy, focusableWhenDisabled: true };
	return (
		<>
			<Button variant="outline" {...shared} onClick={() => onStep("cancelled")}>
				<CircleX aria-hidden />
				Cancel project
			</Button>
			{status === "active" ? (
				<Button variant="outline" {...shared} onClick={() => onStep("on_hold")}>
					<Pause aria-hidden />
					Put on hold
				</Button>
			) : (
				<Button
					variant={status === "planned" ? "default" : "outline"}
					{...shared}
					onClick={() => onStep("active")}
				>
					<Play aria-hidden />
					{status === "planned" ? "Start" : "Resume"}
				</Button>
			)}
			{status !== "planned" && (
				<Button {...shared} onClick={() => onStep("done")}>
					<CircleCheck aria-hidden />
					Done
				</Button>
			)}
		</>
	);
}
