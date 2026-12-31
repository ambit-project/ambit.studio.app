import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { FilePlus2 } from "lucide-react";
import { useState } from "react";
import type { BillingChargesRow } from "#/api/generated/billing/models";
import { DataState } from "#/components/data/DataState";
import { money } from "#/components/data/money";
import { Page } from "#/components/layout/Page";
import { Section } from "#/components/layout/Section";
import { ViewSwitch } from "#/components/lists/ViewSwitch";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { SuccessAlert } from "#/components/messages/SuccessAlert";
import { Button } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { byClient, type ClientCharges } from "#/features/billing/charges/byClient";
import { ChargeList } from "#/features/billing/charges/ChargeList";
import {
	type ChargeView,
	chargesQuery,
	usePrepareDrafts,
	useRestoreCharge,
} from "#/features/billing/charges/chargeQueries";
import { SkipDialog } from "#/features/billing/charges/SkipDialog";

type Props = { view: ChargeView; onView: (view: ChargeView) => void };

const VIEWS = [
	{ name: "Waiting", value: "waiting" },
	{ name: "Not invoiced", value: "skipped" },
] as const;

const EMPTY = {
	waiting: "Nothing waits for an invoice. Finished work and renewals will be here.",
	skipped: "Everything is invoiced or waits for it.",
};

export function ToInvoicePage({ view, onView }: Props) {
	const canManage = useCan("billing.manage");
	const charges = useQuery(chargesQuery(view));
	const prepare = usePrepareDrafts();
	const restore = useRestoreCharge();
	const [skipped, setSkipped] = useState<BillingChargesRow>();
	const waits = view === "waiting";

	const start = (client?: ClientCharges) => {
		restore.reset();
		prepare.mutate({ clientId: client?.id });
	};
	const button = !canManage
		? undefined
		: (charge: BillingChargesRow) =>
				waits ? (
					<Button
						variant="ghost"
						size="sm"
						aria-label={`Skip ${charge.name}, ${charge.clientName}`}
						onClick={() => setSkipped(charge)}
					>
						Skip
					</Button>
				) : (
					<Button
						variant="outline"
						size="sm"
						aria-label={`Restore ${charge.name}, ${charge.clientName}`}
						disabled={restore.isPending}
						onClick={() => {
							prepare.reset();
							restore.mutate(charge);
						}}
					>
						Restore
					</Button>
				);

	return (
		<Page
			title="To invoice"
			card
			actions={
				<div className="flex flex-wrap items-center gap-2">
					{canManage && waits && charges.data && charges.data.length > 0 && (
						<Button disabled={prepare.isPending} focusableWhenDisabled onClick={() => start()}>
							<FilePlus2 aria-hidden />
							Prepare all drafts
						</Button>
					)}
					<ViewSwitch label="Which charges" views={VIEWS} value={view} onChange={onView} />
				</div>
			}
		>
			{prepare.error || restore.error ? (
				<ErrorAlert error={prepare.error ?? restore.error} />
			) : prepare.data ? (
				<Prepared count={prepare.data.draftsCount ?? 0} />
			) : (
				restore.isSuccess && (
					<SuccessAlert>{restore.variables.name} waits for an invoice again.</SuccessAlert>
				)
			)}
			<DataState
				query={charges}
				isEmpty={(items) => items.length === 0}
				empty={<p>{EMPTY[view]}</p>}
			>
				{(items) => (
					<div className="grid gap-4">
						{byClient(items).map((client) => (
							<Section
								key={client.id}
								title={client.name}
								action={
									<div className="flex flex-wrap items-center justify-end gap-x-3 gap-y-1 py-1">
										<span className="font-mono text-xs">
											{client.sums.map(({ net, currency }) => money(net, currency)).join(" + ")}
										</span>
										{canManage && waits && (
											<Button
												variant="outline"
												size="sm"
												aria-label={`Prepare draft for ${client.name}`}
												disabled={prepare.isPending}
												focusableWhenDisabled
												onClick={() => start(client)}
											>
												Prepare draft
											</Button>
										)}
									</div>
								}
							>
								<ChargeList
									label={`Charges of ${client.name}`}
									charges={client.charges}
									button={button}
								/>
							</Section>
						))}
					</div>
				)}
			</DataState>
			{skipped && <SkipDialog charge={skipped} onClose={() => setSkipped(undefined)} />}
		</Page>
	);
}

function Prepared({ count }: { count: number }) {
	return (
		<SuccessAlert>
			{count === 0 ? (
				"Somebody has just prepared these drafts."
			) : (
				<>
					{count === 1 ? "1 draft is ready." : `${count} drafts are ready.`}{" "}
					<Link to="/invoices" search={{ status: "draft" }} className="text-foreground underline">
						Go to drafts
					</Link>
				</>
			)}
		</SuccessAlert>
	);
}
