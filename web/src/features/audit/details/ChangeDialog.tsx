import { Dialog } from "@base-ui/react/dialog";
import { useState } from "react";
import { DialogBody, DialogHeader } from "#/components/forms/FormDialog";
import { ChangeEntry } from "#/components/history/ChangeEntry";
import { HistoryList } from "#/components/history/HistoryList";
import { Tabs } from "#/components/layout/Tabs";
import { recordQuery } from "#/features/audit/auditQueries";
import { type Change, recordOf } from "#/features/audit/changes";
import { Operation } from "#/features/audit/details/Operation";
import { tableOf } from "#/features/audit/tables";
import { valueText } from "#/features/audit/values";

export type Opened = {
	change: Change;
	/** Gets the focus back after closing. */
	button: HTMLElement;
};

type Props = {
	opened: Opened;
	people: ReadonlyMap<string, string> | undefined;
	onClose: () => void;
};

type Part = "change" | "operation" | "record";

/** One change, what was changed together with it, and all that ever happened to this record. */
export function ChangeDialog({ opened: { change, button }, people, onClose }: Props) {
	const [part, setPart] = useState<Part>("change");
	const { name, columns } = tableOf(change.table);
	const show = (column: string, value: unknown) => valueText(change.table, column, value, people);
	return (
		<Dialog.Root open onOpenChange={(open) => !open && onClose()}>
			<Dialog.Portal>
				<Dialog.Backdrop className="fixed inset-0 z-20 bg-overlay" />
				<Dialog.Popup
					finalFocus={() => (button.isConnected ? button : true)}
					className="fixed top-1/2 left-1/2 z-20 flex max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-160 -translate-1/2 flex-col rounded-xl border bg-popover shadow-dialog outline-none"
				>
					<DialogHeader title={`${name}: ${recordOf(change, people)}`} />
					<DialogBody>
						<p className="font-mono text-xs wrap-anywhere text-muted-foreground">
							{change.table} {change.rowId}
						</p>
						<Tabs
							label="Details"
							value={part}
							onChange={setPart}
							tabs={[
								{
									name: "This change",
									value: "change",
									content: <ChangeEntry row={change} columns={columns} show={show} />,
								},
								{
									name: "Whole operation",
									value: "operation",
									content: <Operation change={change} people={people} />,
								},
								{
									name: "Full history",
									value: "record",
									content: (
										<div className="grid gap-4">
											<HistoryList query={recordQuery(change)} columns={columns} show={show} />
										</div>
									),
								},
							]}
						/>
					</DialogBody>
				</Dialog.Popup>
			</Dialog.Portal>
		</Dialog.Root>
	);
}
