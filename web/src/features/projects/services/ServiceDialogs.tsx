import { Plus } from "lucide-react";
import { isStale } from "#/api/ApiError";
import type { DeliveryProjectServicesRow } from "#/api/generated/delivery/models";
import { DialogForm, type FormField } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { useOpened } from "#/components/forms/useOpened";
import { StaleNotice } from "#/components/messages/StaleNotice";
import { DayField } from "#/components/moments/DayField";
import { checkMoment } from "#/components/moments/MomentField";
import { Button } from "#/components/ui/button";
import {
	useAddService,
	useChangeService,
	useReadService,
} from "#/features/projects/services/serviceQueries";
import {
	BILLING,
	isDomain,
	isRenewable,
	KINDS,
	type NewServiceValues,
	type ServiceValues,
	toNewServiceRequest,
	toServiceRequest,
} from "#/features/projects/services/services";

const options = (names: Record<string, string>) =>
	Object.entries(names).map(([value, name]) => ({ value, name }));

const FIELDS: FormField<keyof ServiceValues>[] = [
	{ name: "name", label: "Name" },
	{ name: "kind", label: "Kind", options: options(KINDS) },
	{ name: "domainName", label: "Domain", when: isDomain },
	{ name: "netPrice", label: "Net price", inputMode: "decimal" },
	{
		name: "currencyCode",
		label: "Currency",
		options: ["PLN", "EUR", "USD"].map((code) => ({ value: code, name: code })),
	},
	{ name: "billing", label: "Billing", options: options(BILLING) },
	{
		name: "renewsOn",
		label: "Paid until",
		when: isRenewable,
		check: checkMoment,
		render: (control) => <DayField {...control} />,
	},
];

/** Only of a new service: later each renewal charges the next one. */
const NEW_FIELDS: FormField<keyof NewServiceValues>[] = [
	...FIELDS,
	{
		name: "chargeFirstPeriod",
		label: "Time until then",
		when: isRenewable,
		options: [
			{ value: "yes", name: "Charge the client now" },
			{ value: "no", name: "Already paid for" },
		],
	},
];

const EMPTY: NewServiceValues = {
	name: "",
	kind: "software",
	domainName: "",
	netPrice: "",
	currencyCode: "PLN",
	billing: "one_time",
	renewsOn: "",
	chargeFirstPeriod: "yes",
};

export function NewServiceDialog({ projectId }: { projectId: string }) {
	const add = useAddService();
	return (
		<FormDialog
			title="New service"
			discardTitle="Discard this service?"
			onOpen={add.reset}
			trigger={
				<Button variant="outline">
					<Plus aria-hidden />
					New service
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={NEW_FIELDS}
					values={EMPTY}
					submit="Add service"
					error={add.error}
					onSave={async (values) => {
						await add.mutateAsync({ ...toNewServiceRequest(values), projectId });
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}

type ChangeProps = { service: DeliveryProjectServicesRow; onClose: () => void };

export function ChangeServiceDialog({ service, onClose }: ChangeProps) {
	return (
		<FormDialog
			title="Change service"
			discardTitle="Discard the changes?"
			onOpen={() => {}}
			onClose={onClose}
		>
			{(close) => <ChangeService service={service} onClose={close} />}
		</FormDialog>
	);
}

function ChangeService({ service, onClose }: ChangeProps) {
	const change = useChangeService();
	const read = useReadService();
	const { opened, loading, load } = useOpened(service, () => read(service.id));
	const { id, rowVersion } = opened;
	return (
		<DialogForm
			// Newer data starts the form again.
			key={rowVersion}
			fields={FIELDS}
			values={toValues(opened)}
			submit="Save"
			error={change.error}
			notice={
				isStale(change.error) && (
					<StaleNotice loading={loading} onLoad={async () => (await load()) && change.reset()} />
				)
			}
			onSave={async (typed) => {
				await change.mutateAsync({ ...toServiceRequest(typed), id, rowVersion });
				onClose();
			}}
		/>
	);
}

const toValues = (service: DeliveryProjectServicesRow): ServiceValues => ({
	name: service.name,
	kind: service.kind,
	domainName: service.domainName ?? "",
	netPrice: String(service.netPrice),
	currencyCode: service.currencyCode,
	billing: service.billing,
	renewsOn: service.renewsOn ?? "",
});
