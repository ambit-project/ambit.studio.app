import { cn } from "cn";
import { ArrowDown, ArrowUp } from "lucide-react";
import { amount } from "#/components/data/money";
import { None } from "#/components/data/None";
import type { SalesMonth } from "#/features/reports/reportQueries";

const signed = (value: number, text: string) => (value > 0 ? `+${text}` : text);

/** The sign, the arrow and the colour say the same. A month that still lasts has no colour, because it will grow. */
export function Change({ month }: { month: SalesMonth }) {
	const { change, isFinished } = month;
	const Icon = change > 0 ? ArrowUp : ArrowDown;
	return (
		<span
			className={cn(
				"inline-flex items-center gap-1 font-mono text-xs whitespace-nowrap",
				isFinished && change > 0 && "text-success-strong",
				isFinished && change < 0 && "text-destructive",
			)}
		>
			{change !== 0 && <Icon className="size-3.5" aria-hidden />}
			{signed(change, amount(change))}
		</span>
	);
}

export function Percent({ value }: { value: number | null }) {
	return value === null ? (
		<None />
	) : (
		<span className="font-mono text-xs">{signed(value, `${value.toFixed(1)}%`)}</span>
	);
}
