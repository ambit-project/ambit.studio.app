import { Dialog } from "@base-ui/react/dialog";
import { History } from "lucide-react";
import { DialogBody, DialogHeader } from "#/components/forms/FormDialog";
import { HistoryList, type HistoryProps } from "#/components/history/HistoryList";
import { Button } from "#/components/ui/button";

type Props = HistoryProps & {
	/** What it is the history of. */
	name: string;
};

/** Who changed what, from which value to which. */
export function HistoryDialog({ name, ...history }: Props) {
	return (
		<Dialog.Root>
			<Dialog.Trigger render={<Button variant="outline" />}>
				<History aria-hidden />
				History
			</Dialog.Trigger>
			<Dialog.Portal>
				<Dialog.Backdrop className="fixed inset-0 z-20 bg-overlay" />
				<Dialog.Popup className="fixed top-1/2 left-1/2 z-20 flex max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-160 -translate-1/2 flex-col rounded-xl border bg-popover shadow-dialog outline-none">
					<DialogHeader title={`History of ${name}`} />
					<DialogBody>
						<HistoryList {...history} />
					</DialogBody>
				</Dialog.Popup>
			</Dialog.Portal>
		</Dialog.Root>
	);
}
