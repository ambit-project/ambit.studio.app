import { useQuery } from "@tanstack/react-query";
import { useNavigate } from "@tanstack/react-router";
import { Pencil, Plus } from "lucide-react";
import { isStale } from "#/api/ApiError";
import type { DeliveryProjectsRow } from "#/api/generated/delivery/models";
import { projectPeopleQuery } from "#/api/peopleQueries";
import { DialogForm, type FormField } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { useOpened } from "#/components/forms/useOpened";
import { StaleNotice } from "#/components/messages/StaleNotice";
import { DayField } from "#/components/moments/DayField";
import { checkMoment } from "#/components/moments/MomentField";
import { Button } from "#/components/ui/button";
import { useMe } from "#/features/auth/authQueries";
import { ClientChoice } from "#/features/projects/forms/ClientChoice";
import {
	useChangeProject,
	useCreateProject,
	useReadProject,
} from "#/features/projects/projectQueries";

type AboutName = "name" | "managerId" | "startsOn" | "endsOn";

const CLIENT: FormField<"clientId"> = {
	name: "clientId",
	label: "Client",
	render: (control) => <ClientChoice {...control} />,
};

function useAboutFields(present?: { value: string; name: string }): FormField<AboutName>[] {
	const people = useQuery(projectPeopleQuery).data ?? [];
	// The present leader may no longer work on projects.
	const missing = present && !people.some(({ value }) => value === present.value);
	return [
		{ name: "name", label: "Name" },
		{ name: "managerId", label: "Leader", options: missing ? [present, ...people] : people },
		{
			name: "startsOn",
			label: "Starts",
			check: checkMoment,
			render: (control) => <DayField {...control} />,
		},
		{
			name: "endsOn",
			label: "Ends",
			check: checkMoment,
			render: (control) => <DayField {...control} />,
		},
	];
}

/** An empty day is no day. */
const toRequest = <T extends { startsOn: string; endsOn: string }>(values: T) => ({
	...values,
	startsOn: values.startsOn || null,
	endsOn: values.endsOn || null,
});

export function NewProjectDialog() {
	const create = useCreateProject();
	const navigate = useNavigate();
	const me = useMe();
	const about = useAboutFields({ value: me.id, name: me.name });
	return (
		<FormDialog
			title="New project"
			discardTitle="Discard this project?"
			onOpen={create.reset}
			trigger={
				<Button>
					<Plus aria-hidden />
					New project
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={[CLIENT, ...about]}
					values={{ clientId: "", name: "", managerId: me.id, startsOn: "", endsOn: "" }}
					submit="Add project"
					error={create.error}
					onSave={async ({ clientId, ...values }) => {
						const projectId = await create.mutateAsync({
							...toRequest(values),
							clientId: clientId || null,
						});
						close();
						await navigate({ to: "/projects/$projectId", params: { projectId } });
					}}
				/>
			)}
		</FormDialog>
	);
}

export function ChangeProjectDialog({ project }: { project: DeliveryProjectsRow }) {
	const change = useChangeProject();
	return (
		<FormDialog
			title="Change project"
			discardTitle="Discard the changes?"
			onOpen={change.reset}
			trigger={
				<Button variant="outline">
					<Pencil aria-hidden />
					Change
				</Button>
			}
		>
			{(close) => <ChangeProject project={project} change={change} onClose={close} />}
		</FormDialog>
	);
}

type ChangeProps = {
	project: DeliveryProjectsRow;
	change: ReturnType<typeof useChangeProject>;
	onClose: () => void;
};

function ChangeProject({ project, change, onClose }: ChangeProps) {
	const read = useReadProject();
	const { opened, loading, load } = useOpened(project, () => read(project.id));
	const { id, rowVersion, name, managerId, managerName, startsOn, endsOn } = opened;
	return (
		<DialogForm
			// Newer data starts the form again.
			key={rowVersion}
			fields={useAboutFields({ value: managerId, name: managerName ?? "Unknown" })}
			values={{ name, managerId, startsOn: startsOn ?? "", endsOn: endsOn ?? "" }}
			submit="Save"
			error={change.error}
			notice={
				isStale(change.error) && (
					<StaleNotice loading={loading} onLoad={async () => (await load()) && change.reset()} />
				)
			}
			onSave={async (typed) => {
				await change.mutateAsync({ ...toRequest(typed), id, rowVersion });
				onClose();
			}}
		/>
	);
}
