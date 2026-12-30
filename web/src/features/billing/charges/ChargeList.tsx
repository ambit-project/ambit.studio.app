import type { ReactNode } from "react";
import type { BillingChargesRow } from "#/api/generated/billing/models";
import { dayKey } from "#/components/data/dates";
import { money } from "#/components/data/money";
import { dayText, periodText } from "#/components/moments/days";

type Props = {
	label: string;
	charges: BillingChargesRow[];
	/** Nothing for somebody who may only look. */
	button: ((charge: BillingChargesRow) => ReactNode) | undefined;
};

/** A list and not a table, because each client has only a few. */
export function ChargeList({ label, charges, button }: Props) {
	return (
		<ul aria-label={label} className="grid">
			{charges.map((charge) => (
				<li
					key={charge.id}
					className="flex flex-wrap items-center gap-x-4 gap-y-0.5 border-b py-2 first:pt-0 last:border-b-0 last:pb-0"
				>
					<time
						dateTime={charge.chargedAt}
						className="min-w-24 font-mono text-xs text-muted-foreground"
					>
						{dayText(dayKey(charge.chargedAt))}
					</time>
					<span className="min-w-0 wrap-anywhere">
						<span className="font-semibold">{charge.name}</span>
						{charge.domainName && charge.domainName !== charge.name && (
							<span className="ml-2 font-mono text-xs">{charge.domainName}</span>
						)}{" "}
						<span className="font-mono text-xs text-muted-foreground">{charge.projectCode}</span>
					</span>
					{charge.periodFrom && charge.periodTo && (
						<span className="text-muted-foreground">
							{periodText(charge.periodFrom, charge.periodTo)}
						</span>
					)}
					{charge.skipReason && (
						<span className="text-muted-foreground wrap-anywhere">{charge.skipReason}</span>
					)}
					<span className="ml-auto flex items-center gap-3">
						<span className="font-mono text-xs whitespace-nowrap">
							{money(charge.netPrice, charge.currencyCode)}
						</span>
						{button?.(charge)}
					</span>
				</li>
			))}
		</ul>
	);
}
