import { Dialog } from "@base-ui/react/dialog";
import { Check, Copy } from "lucide-react";
import { type ReactNode, useState } from "react";
import { DialogBody, DialogHeader } from "#/components/forms/FormDialog";
import { Button } from "#/components/ui/button";

type Props = {
	title: string;
	/** Nothing is open without it. */
	secret: string | undefined;
	/** What to do with it now. */
	children: ReactNode;
	/** For something that goes to another program, and not to a person. */
	copied?: boolean;
	onClose: () => void;
};

/** The only moment when something secret can be read. A click next to the window does not close it. */
export function SecretDialog({ title, secret, children, copied, onClose }: Props) {
	return (
		<Dialog.Root
			open={secret !== undefined}
			onOpenChange={(open) => open || onClose()}
			disablePointerDismissal
		>
			<Dialog.Portal>
				<Dialog.Backdrop className="fixed inset-0 z-20 bg-overlay" />
				<Dialog.Popup className="fixed top-1/2 left-1/2 z-20 w-[calc(100%-2rem)] max-w-120 -translate-1/2 rounded-xl border bg-popover shadow-dialog outline-none">
					<DialogHeader title={title} />
					<DialogBody>
						<p>{children}</p>
						<code className="rounded-md border border-line bg-muted px-3 py-2.5 text-center font-mono text-lg wrap-anywhere select-all">
							{secret}
						</code>
						{copied && secret && <CopyButton text={secret} />}
					</DialogBody>
					<div className="flex justify-end rounded-b-xl border-t bg-muted px-4 py-2.5">
						<Dialog.Close render={<Button />}>Done</Dialog.Close>
					</div>
				</Dialog.Popup>
			</Dialog.Portal>
		</Dialog.Root>
	);
}

function CopyButton({ text }: { text: string }) {
	const [result, setResult] = useState<"copied" | "refused">();
	const copy = async () => {
		try {
			// Without HTTPS a browser has no clipboard at all.
			await navigator.clipboard.writeText(text);
			setResult("copied");
		} catch {
			setResult("refused");
		}
	};
	return (
		<div className="flex flex-wrap items-center gap-3">
			<Button variant="outline" onClick={copy}>
				{result === "copied" ? <Check aria-hidden /> : <Copy aria-hidden />}
				Copy
			</Button>
			<span role="status" className="text-muted-foreground">
				{result === "copied" && "Copied"}
				{result === "refused" && "The browser does not allow it. Select the text and copy it."}
			</span>
		</div>
	);
}
