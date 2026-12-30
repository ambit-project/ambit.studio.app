import { useQuery } from "@tanstack/react-query";
import { RefreshCw } from "lucide-react";
import { useState } from "react";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { SuccessAlert } from "#/components/messages/SuccessAlert";
import { daysToMonthEnd, today } from "#/components/moments/days";
import { Button } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { renewalsQuery, useRenewMonthly } from "#/features/projects/services/serviceQueries";

const services = (count: number) => `${count} monthly service${count === 1 ? "" : "s"}`;

/** One button for all monthly services of this month. Nothing when none is waiting, or for somebody who may only look. */
export function useMonthlyRenewal() {
	const canManage = useCan("projects.manage");
	const renewals = useQuery(renewalsQuery(daysToMonthEnd(today())));
	const renewal = useRenewMonthly();
	const [asked, setAsked] = useState(false);
	const waiting = renewals.data?.filter(({ billing }) => billing === "monthly").length ?? 0;
	return {
		reset: renewal.reset,
		button: canManage && waiting > 0 && (
			<Button variant="outline" disabled={renewal.isPending} onClick={() => setAsked(true)}>
				<RefreshCw aria-hidden />
				Renew monthly ({waiting})
			</Button>
		),
		message: renewal.error ? (
			<ErrorAlert error={renewal.error} />
		) : renewal.data ? (
			<SuccessAlert>Renewed: {services(renewal.data.renewedCount ?? 0)}.</SuccessAlert>
		) : undefined,
		window: (
			<ConfirmDialog
				open={asked}
				title={`Renew ${services(waiting)}?`}
				keep="Not now"
				confirm="Renew all"
				ordinary
				onKeep={() => setAsked(false)}
				onConfirm={() => {
					setAsked(false);
					renewal.mutate();
				}}
			>
				Each one that is paid for until this month gets one more month, and its client is charged.
			</ConfirmDialog>
		),
	};
}
