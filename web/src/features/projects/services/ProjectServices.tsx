import { useQuery } from "@tanstack/react-query";
import { CircleCheck, CircleX, Pencil, RefreshCw } from "lucide-react";
import { useState } from "react";
import type {
	DeliveryProjectServicesRow,
	DeliveryProjectsRow,
} from "#/api/generated/delivery/models";
import { DataState } from "#/components/data/DataState";
import { ActionsMenu } from "#/components/layout/ActionsMenu";
import { Section } from "#/components/layout/Section";
import { useCan } from "#/features/auth/authQueries";
import { ChangeServiceDialog, NewServiceDialog } from "#/features/projects/services/ServiceDialogs";
import { ServiceCards, ServiceTable } from "#/features/projects/services/ServiceList";
import { servicesQuery } from "#/features/projects/services/serviceQueries";
import { useServiceSteps } from "#/features/projects/services/useServiceSteps";
import { isClosed } from "#/features/projects/statuses";

/** What is delivered in this project. A closed one gets nothing new, but its domains still need renewals. */
export function ProjectServices({ project }: { project: DeliveryProjectsRow }) {
	const canManage = useCan("projects.manage");
	const services = useQuery(servicesQuery(project.id));
	const steps = useServiceSteps();
	const [changed, setChanged] = useState<DeliveryProjectServicesRow>();

	const actions = canManage
		? (service: DeliveryProjectServicesRow) =>
				service.status === "active" && (
					<ActionsMenu
						label={`Actions for ${service.name}`}
						actions={[
							...(service.renewsOn
								? [{ name: "Renew", icon: RefreshCw, onChoose: () => steps.take(service, "renew") }]
								: []),
							...(service.billing === "one_time"
								? [
										{
											name: "Finish",
											icon: CircleCheck,
											onChoose: () => steps.take(service, "finish"),
										},
									]
								: []),
							{ name: "Change", icon: Pencil, onChoose: () => setChanged(service) },
							{ name: "Cancel", icon: CircleX, onChoose: () => steps.take(service, "cancel") },
						]}
					/>
				)
		: undefined;

	return (
		<Section
			title="Services"
			action={canManage && !isClosed(project.status) && <NewServiceDialog projectId={project.id} />}
		>
			{steps.message && <div className="md:py-4">{steps.message}</div>}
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
			{changed && <ChangeServiceDialog service={changed} onClose={() => setChanged(undefined)} />}
			{steps.windows}
		</Section>
	);
}
