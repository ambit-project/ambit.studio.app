import { TriangleAlert } from "lucide-react";
import type { CrmLeadsRow } from "#/api/generated/crm/models";
import { day } from "#/components/data/dates";
import { None } from "#/components/data/None";

type Props = { lead: Pick<CrmLeadsRow, "closedAt" | "nextStepAt"> };

/** When somebody will do something about the lead. An open one without it is likely to be forgotten. */
export function NextStep({ lead: { closedAt, nextStepAt } }: Props) {
	if (!nextStepAt) {
		return closedAt ? <None /> : <Warning>No next step</Warning>;
	}
	const date = (
		<time dateTime={nextStepAt} className="font-mono text-xs whitespace-nowrap">
			{day(nextStepAt)}
		</time>
	);
	return !closedAt && new Date(nextStepAt) < new Date() ? <Warning>Overdue {date}</Warning> : date;
}

function Warning({ children }: { children: React.ReactNode }) {
	return (
		<span className="inline-flex items-center gap-1 text-warning-strong">
			<TriangleAlert className="size-3.5 shrink-0" aria-hidden />
			<span>{children}</span>
		</span>
	);
}
