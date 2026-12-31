import { useNavigate } from "@tanstack/react-router";
import { Plus } from "lucide-react";
import { isStale } from "#/api/ApiError";
import type { MarketingRequestsRow } from "#/api/generated/marketing/models";
import { TextAreaField } from "#/components/fields/TextAreaField";
import { DialogForm, type FieldControl, type FormField } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { useOpened } from "#/components/forms/useOpened";
import { StaleNotice } from "#/components/messages/StaleNotice";
import { DayField } from "#/components/moments/DayField";
import { checkMoment } from "#/components/moments/MomentField";
import { Button } from "#/components/ui/button";
import {
	useChangeRequest,
	useCreateRequest,
	useReadRequest,
	useReturnRequest,
	useSubmitRequest,
} from "#/features/marketing/requestQueries";
import { CHANNEL_OPTIONS, KIND_OPTIONS } from "#/features/marketing/requests";

type AboutName = "title" | "kind" | "channel" | "dueOn" | "description";

const longText =
	(rows: number) =>
	({ onChange, ...control }: FieldControl) => (
		<TextAreaField {...control} rows={rows} onChange={(event) => onChange(event.target.value)} />
	);

const ABOUT: FormField<AboutName>[] = [
	{ name: "title", label: "Title" },
	{ name: "kind", label: "Kind", options: KIND_OPTIONS },
	{
		name: "channel",
		label: "Channel",
		options: CHANNEL_OPTIONS,
		none: "Choose",
		when: ({ kind }) => kind === "social_post",
	},
	{
		name: "dueOn",
		label: "Due",
		check: checkMoment,
		render: (control) => <DayField {...control} />,
	},
	{ name: "description", label: "What is needed", render: longText(6) },
];

/** A campaign has no channel, also when one was chosen before the kind was changed. */
const toRequest = (values: Record<AboutName, string>) => ({
	...values,
	channel: (values.kind === "social_post" && values.channel) || null,
	dueOn: values.dueOn || null,
	description: values.description || null,
});

export function NewRequestDialog() {
	const create = useCreateRequest();
	const navigate = useNavigate();
	return (
		<FormDialog
			title="New request"
			discardTitle="Discard this request?"
			onOpen={create.reset}
			trigger={
				<Button>
					<Plus aria-hidden />
					New request
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={ABOUT}
					values={{ title: "", kind: "social_post", channel: "", dueOn: "", description: "" }}
					submit="Add request"
					error={create.error}
					onSave={async (values) => {
						const requestId = await create.mutateAsync(toRequest(values));
						close();
						await navigate({ to: "/marketing/$requestId", params: { requestId } });
					}}
				/>
			)}
		</FormDialog>
	);
}

type Props = { request: MarketingRequestsRow; onClose: () => void };

/*
 * The windows below belong to the page and not to their buttons. When somebody else moves the request, the button goes
 * away, and the window with what was typed must not go with it.
 */

export function ChangeRequestDialog({ request, onClose }: Props) {
	const change = useChangeRequest();
	return (
		<RequestDialog
			request={request}
			title="Change request"
			discardTitle="Discard the changes?"
			submit="Save"
			fields={ABOUT}
			valuesOf={({ title, kind, channel, dueOn, description }) => ({
				title,
				kind,
				channel: channel ?? "",
				dueOn,
				description: description ?? "",
			})}
			saving={change}
			onSave={(values, key) => change.mutateAsync({ ...toRequest(values), ...key })}
			onClose={onClose}
		/>
	);
}

export function SubmitRequestDialog({ request, onClose }: Props) {
	const submit = useSubmitRequest();
	return (
		<RequestDialog
			request={request}
			title="Send for review"
			discardTitle="Discard the result?"
			submit="Send"
			fields={[{ name: "result", label: "Result", render: longText(10) }]}
			// After a return the work goes on from the last text.
			valuesOf={({ result }) => ({ result: result ?? "" })}
			saving={submit}
			onSave={(values, key) => submit.mutateAsync({ ...values, ...key })}
			onClose={onClose}
		/>
	);
}

export function ReturnRequestDialog({ request, onClose }: Props) {
	const giveBack = useReturnRequest();
	return (
		<RequestDialog
			request={request}
			title="Return for changes"
			discardTitle="Discard the comment?"
			submit="Return"
			fields={[{ name: "comment", label: "What to improve", render: longText(5) }]}
			valuesOf={() => ({ comment: "" })}
			saving={giveBack}
			onSave={(values, key) => giveBack.mutateAsync({ ...values, ...key })}
			onClose={onClose}
		/>
	);
}

type RequestDialogProps<Name extends string> = Props & {
	title: string;
	discardTitle: string;
	submit: string;
	fields: FormField<Name>[];
	valuesOf: (request: MarketingRequestsRow) => Record<Name, string>;
	saving: { error: unknown; reset: () => void };
	onSave: (
		values: Record<Name, string>,
		key: Pick<MarketingRequestsRow, "id" | "rowVersion">,
	) => Promise<unknown>;
};

/** A window about the request as it was when the window opened. */
function RequestDialog<Name extends string>({
	request,
	title,
	discardTitle,
	submit,
	fields,
	valuesOf,
	saving,
	onSave,
	onClose,
}: RequestDialogProps<Name>) {
	const read = useReadRequest();
	const { opened, loading, load } = useOpened(request, () => read(request.id));
	const { id, rowVersion } = opened;
	return (
		<FormDialog title={title} discardTitle={discardTitle} onOpen={() => {}} onClose={onClose}>
			{(close) => (
				<DialogForm
					// Newer data starts the form again.
					key={rowVersion}
					fields={fields}
					values={valuesOf(opened)}
					submit={submit}
					error={saving.error}
					notice={
						isStale(saving.error) && (
							<StaleNotice
								loading={loading}
								onLoad={async () => (await load()) && saving.reset()}
							/>
						)
					}
					onSave={async (values) => {
						await onSave(values, { id, rowVersion });
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
