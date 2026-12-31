import type { UseMutationResult } from "@tanstack/react-query";
import { cn } from "cn";
import { Camera } from "lucide-react";
import { type ReactNode, useRef, useState } from "react";
import { Field } from "#/components/fields/Field";
import { DialogBody, DialogButtons, FormDialog } from "#/components/forms/FormDialog";
import { contentOf } from "#/components/forms/pictures";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { Button } from "#/components/ui/button";
import { CONTROL } from "#/components/ui/control";

type Props = {
	/** What it is, e.g. picture. */
	what: string;
	/** There is already one. */
	exists: boolean;
	hint: string;
	/** Makes it as the API wants it. Returns its address, or nothing when it is not a picture. */
	prepare: (file: File) => Promise<string | undefined>;
	/** As it will look, or as it looks now when nothing is chosen. */
	preview: (address: string | undefined) => ReactNode;
	/** Sends the content in Base64. */
	change: UseMutationResult<unknown, Error, string>;
};

/** The new picture is shown as it will look, before it is sent. */
export function PictureDialog({ change, ...props }: Props) {
	const title = `${props.exists ? "Change" : "Add"} ${props.what}`;
	return (
		<FormDialog
			trigger={
				<Button variant="outline">
					<Camera aria-hidden />
					{title}
				</Button>
			}
			title={title}
			discardTitle={`Discard the new ${props.what}?`}
			onOpen={() => change.reset()}
		>
			{(close) => <PictureForm {...props} change={change} onDone={close} />}
		</FormDialog>
	);
}

function PictureForm({
	what,
	exists,
	hint,
	prepare,
	preview,
	change,
	onDone,
}: Props & { onDone: () => void }) {
	const input = useRef<HTMLInputElement>(null);
	const [picture, setPicture] = useState<string>();
	const [wrong, setWrong] = useState<string>();

	const choose = async (file: File | undefined) => {
		change.reset();
		const prepared = file && (await prepare(file));
		setPicture(prepared);
		setWrong(file && !prepared ? "This file is not a picture that can be opened." : undefined);
	};

	return (
		<form
			noValidate
			className="flex min-h-0 flex-col"
			onSubmit={(event) => {
				event.preventDefault();
				if (picture) {
					change.mutate(contentOf(picture), { onSuccess: onDone });
				} else {
					setWrong((current) => current ?? "Choose a file.");
					input.current?.focus();
				}
			}}
		>
			<DialogBody>
				{change.error && <ErrorAlert error={change.error} />}
				<div className="grid justify-items-center gap-2">
					{preview(picture)}
					<p role="status" className="text-sm text-muted-foreground">
						{picture
							? "This is how it will look."
							: exists
								? `The ${what} now.`
								: `No ${what} yet.`}
					</p>
				</div>
				<Field label={what.replace(/^./, (first) => first.toUpperCase())} hint={hint} error={wrong}>
					{(control) => (
						<input
							{...control}
							ref={input}
							type="file"
							accept="image/jpeg,image/png,image/webp"
							className={cn(
								CONTROL,
								"h-auto py-1 pr-2 pl-1 text-sm file:mr-3 file:h-7 file:rounded-md file:border-0 file:bg-accent file:px-3 file:font-medium file:text-foreground",
							)}
							onChange={(event) => choose(event.target.files?.[0])}
						/>
					)}
				</Field>
			</DialogBody>
			<DialogButtons saving={change.isPending} submit={`Save ${what}`} />
		</form>
	);
}
