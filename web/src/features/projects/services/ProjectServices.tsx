import { useQuery } from "@tanstack/react-query";
import { CircleCheck, CircleX, Pencil, RefreshCw } from "lucide-react";
import { useState } from "react";
import type {
	DeliveryProjectServicesRow,
	DeliveryProjectsRow,
} from "#/api/generated/delivery/models";
import { DataState } from "#/components/data/DataState";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { ActionsMenu } from "#/components/layout/ActionsMenu";
import { Section } from "#/components/layout/Section";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { dayText } from "#/components/moments/days";
import { useCan } from "#/features/auth/authQueries";
import { ChangeServiceDialog, NewServiceDialog } from "#/features/projects/services/ServiceDialogs";
import { ServiceCards, ServiceTable } from "#/features/projects/services/ServiceList";
import {
	type ServiceStep,
	servicesQuery,
	useServiceStep,
} from "#/features/projects/services/serviceQueries";
import { renewedUntil } from "#/features/projects/services/services";
import { isClosed } from "#/features/projects/statuses";

type Chosen = { action: ServiceStep | "change"; service: DeliveryProjectServicesRow };

const RESULTS = { renew: "renewed", finish: "finished", cancel: "cancelled" };

/** What is delivered in this project. A closed one gets nothing new, but its domains still need renewals. */
export function ProjectServices({ project }: { project: DeliveryProjectsRow }) {
	const canManage = useCan("projects.manage");
	const services = useQuery(servicesQuery(project.id));
	const step = useServiceStep();
	const [chosen, setChosen] = useState<Chosen>();
	const close = () => setChosen(undefined);
	const choose = (action: Chosen["action"], service: DeliveryProjectServicesRow) => () => {
		step.reset();
		setChosen({ action, service });
	};
	const question =
		chosen && chosen.action !== "change" ? questionOf(chosen.action, chosen.service) : undefined;

	const actions = canManage
		? (service: DeliveryProjectServicesRow) =>
				service.status === "active" && (
					<ActionsMenu
						label={`Actions for ${service.name}`}
						actions={[
							...(service.renewsOn
								? [{ name: "Renew", icon: RefreshCw, onChoose: choose("renew", service) }]
								: []),
							...(service.billing === "one_time"
								? [{ name: "Finish", icon: CircleCheck, onChoose: choose("finish", service) }]
								: []),
							{ name: "Change", icon: Pencil, onChoose: choose("change", service) },
							{ name: "Cancel", icon: CircleX, onChoose: choose("cancel", service) },
						]}
					/>
				)
		: undefined;

	return (
		<Section
			title="Services"
			action={canManage && !isClosed(project.status) && <NewServiceDialog projectId={project.id} />}
		>
			{step.error && (
				<div className="md:py-4">
					<ErrorAlert error={step.error} />
				</div>
			)}
			<DataState
				query={services}
				isEmpty={({ items }) => items.length === 0}
				empty={<p>There are no services yet.</p>}
			>
				{({ items }) => (
					<div>
						<ServiceTable services={items} actions={actions} />
						<ServiceCards services={items} actions={actions} />
					</div>
				)}
			</DataState>
			<p role="status" className="sr-only">
				{step.isSuccess && `${step.variables.service.name} is ${RESULTS[step.variables.step]}.`}
			</p>
			{chosen?.action === "change" && (
				<ChangeServiceDialog service={chosen.service} onClose={close} />
			)}
			<ConfirmDialog
				open={question !== undefined}
				title={question?.title ?? ""}
				keep="Not now"
				confirm={question?.confirm ?? ""}
				ordinary={chosen?.action !== "cancel"}
				onKeep={close}
				onConfirm={() => {
					close();
					if (chosen && chosen.action !== "change") {
						step.mutate({ service: chosen.service, step: chosen.action });
					}
				}}
			>
				{question?.text}
			</ConfirmDialog>
		</Section>
	);
}

function questionOf(step: ServiceStep, { name, renewsOn, billing }: DeliveryProjectServicesRow) {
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
