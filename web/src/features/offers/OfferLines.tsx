import type { ReactNode } from "react";
import type { CrmOfferLinesRow } from "#/api/generated/crm/models";
import { cents, quantity, unitPrice } from "#/components/data/numbers";
import { Table } from "#/components/data/Table";

type Props = {
	lines: CrmOfferLinesRow[];
	/** Only of a draft, and nothing for somebody who may only look. */
	actions: ((line: CrmOfferLinesRow) => ReactNode) | undefined;
};

const NUMBER = "text-right font-mono text-xs whitespace-nowrap";

export function OfferLines({ lines, actions }: Props) {
	return (
		<div>
			<Table
				label="Lines"
				head={[
					{ name: "No.", className: "w-12" },
					"Description",
					{ name: "Quantity", className: "text-right" },
					{ name: "Net price", className: "text-right" },
					{ name: "Net", className: "text-right" },
					...(actions ? [{ name: "Actions", className: "w-20" }] : []),
				]}
			>
				{lines.map((line, index) => (
					<tr key={line.id}>
						<td className="font-mono text-xs">{index + 1}</td>
						<td className="wrap-anywhere">{line.description}</td>
						<td className={NUMBER}>{quantity(line.quantity)}</td>
						<td className={NUMBER}>{unitPrice(line.unitPrice)}</td>
						<td className={NUMBER}>{cents(line.net)}</td>
						{actions && <td>{actions(line)}</td>}
					</tr>
				))}
			</Table>
			<ul aria-label="Lines" className="md:hidden">
				{lines.map((line) => (
					<li key={line.id} className="flex items-start gap-2 border-b py-2.5 last:border-b-0">
						<div className="grid min-w-0 flex-1 gap-0.5">
							<span className="font-semibold wrap-anywhere">{line.description}</span>
							<span className="flex flex-wrap justify-between gap-x-3 font-mono text-xs">
								<span>
									{quantity(line.quantity)} × {unitPrice(line.unitPrice)}
								</span>
								<span>{cents(line.net)}</span>
							</span>
						</div>
						{actions?.(line)}
					</li>
				))}
			</ul>
		</div>
	);
}
