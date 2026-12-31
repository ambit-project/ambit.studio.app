import { Dialog } from "@base-ui/react/dialog";
import { DialogBody, DialogHeader } from "#/components/forms/FormDialog";
import { Button } from "#/components/ui/button";

export type NewPassword = { name: string; password: string };

/** The only moment when this password can be read. A click next to the window does not close it. */
export function TemporaryPassword({
	shown,
	onClose,
}: {
	shown: NewPassword | undefined;
	onClose: () => void;
}) {
	return (
		<Dialog.Root
			open={shown !== undefined}
			onOpenChange={(open) => open || onClose()}
			disablePointerDismissal
		>
			<Dialog.Portal>
				<Dialog.Backdrop className="fixed inset-0 z-20 bg-overlay" />
				<Dialog.Popup className="fixed top-1/2 left-1/2 z-20 w-[calc(100%-2rem)] max-w-120 -translate-1/2 rounded-xl border bg-popover shadow-dialog outline-none">
					<DialogHeader title="Temporary password" />
					<DialogBody>
						<p>
							Give it to <strong>{shown?.name}</strong> in person. It has to be changed after the
							first sign-in, and it will not be shown again.
						</p>
						<code className="rounded-md border border-line bg-muted px-3 py-2.5 text-center font-mono text-lg wrap-anywhere select-all">
							{shown?.password}
						</code>
					</DialogBody>
					<div className="flex justify-end rounded-b-xl border-t bg-muted px-4 py-2.5">
						<Dialog.Close render={<Button />}>Done</Dialog.Close>
					</div>
				</Dialog.Popup>
			</Dialog.Portal>
		</Dialog.Root>
	);
}
