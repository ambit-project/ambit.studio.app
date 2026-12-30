import { useQuery } from "@tanstack/react-query";
import { errorText } from "#/api/ApiError";
import { usePaused } from "#/components/fields/usePaused";
import { dayText } from "#/components/moments/days";
import { cents } from "#/features/billing/numbers";
import { previewQuery } from "#/features/billing/payments/paymentQueries";

type Props = { clientId: string; currency: string; amount: number | null };

/** Which invoices the payment will cover. The database chooses them, so here is only what it says. */
export function PaymentPreview({ clientId, currency, amount }: Props) {
	const paused = usePaused(amount);
	const ready = clientId !== "" && paused !== null && paused > 0;
	const preview = useQuery({
		...previewQuery({ clientId, currencyCode: currency, amount: paused ?? 0 }),
		enabled: ready,
		staleTime: 0,
	});
	// An answer for an earlier amount would be wrong.
	const rows = ready && paused === amount ? preview.data : undefined;
	const rest = rows && (amount ?? 0) - rows.reduce((sum, { covers }) => sum + (covers ?? 0), 0);
	return (
		<div aria-live="polite" className="min-h-6 text-sm">
			{ready && preview.error && <p className="text-destructive">{errorText(preview.error)}</p>}
			{rows && (
				<ul aria-label="What it covers" className="grid gap-1 rounded-md bg-muted px-3 py-2">
					{rows.map(({ invoiceId, number, dueOn, unpaid, covers }) => (
						<li key={invoiceId} className="flex flex-wrap justify-between gap-x-3">
							<span>
								<span className="font-semibold">{number}</span>, due {dueOn && dayText(dueOn)}
							</span>
							<span>
								<span className="font-mono text-xs">{cents(covers)}</span>
								{covers === unpaid ? ", all of it" : ` of ${cents(unpaid)}`}
							</span>
						</li>
					))}
					{/* Less than half a cent comes only from adding in the browser. */}
					{rest !== undefined && rest >= 0.005 && (
						<li className="flex flex-wrap justify-between gap-x-3">
							<span>Waits for the next invoice</span>
							<span className="font-mono text-xs">{cents(rest)}</span>
						</li>
					)}
				</ul>
			)}
		</div>
	);
}
