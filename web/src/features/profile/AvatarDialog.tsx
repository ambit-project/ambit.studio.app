import { cn } from "cn";
import { Camera } from "lucide-react";
import { useRef, useState } from "react";
import { Field } from "#/components/fields/Field";
import { DialogBody, DialogButtons, FormDialog } from "#/components/forms/FormDialog";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { Avatar, pictureOf } from "#/components/people/Avatar";
import { Button } from "#/components/ui/button";
import { CONTROL } from "#/components/ui/control";
import { contentOf, cropPicture } from "#/features/profile/cropPicture";
import { useChangeAvatar } from "#/features/profile/profileQueries";

type Props = { person: { id: string; name: string; avatar: string | null } };

/** The new picture is shown as it will look, before it is sent. */
export function AvatarDialog({ person }: Props) {
	const change = useChangeAvatar(person.id);
	return (
		<FormDialog
			trigger={
				<Button variant="outline">
					<Camera aria-hidden />
					{person.avatar ? "Change picture" : "Add picture"}
				</Button>
			}
			title={person.avatar ? "Change picture" : "Add picture"}
			discardTitle="Discard the new picture?"
			onOpen={() => change.reset()}
		>
			{(close) => <AvatarForm person={person} change={change} onDone={close} />}
		</FormDialog>
	);
}

type FormProps = Props & { change: ReturnType<typeof useChangeAvatar>; onDone: () => void };

function AvatarForm({ person: { name, avatar }, change, onDone }: FormProps) {
	const input = useRef<HTMLInputElement>(null);
	const [picture, setPicture] = useState<string>();
	const [wrong, setWrong] = useState<string>();

	const choose = async (file: File | undefined) => {
		change.reset();
		const cropped = file && (await cropPicture(file));
		setPicture(cropped);
		setWrong(file && !cropped ? "This file is not a picture that can be opened." : undefined);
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
					<Avatar name={name} size="preview" picture={picture ?? pictureOf(avatar)} />
					<p role="status" className="text-sm text-muted-foreground">
						{picture
							? "This is how it will look."
							: avatar
								? "Your picture now."
								: "No picture yet."}
					</p>
				</div>
				<Field
					label="Picture"
					hint="JPEG, PNG or WebP. Only the middle is used, cut to a square."
					error={wrong}
				>
					{(control) => (
						<input
							{...control}
							ref={input}
							type="file"
							accept="image/jpeg,image/png,image/webp"
							className={cn(
								CONTROL,
								"h-auto py-1 pr-2 pl-1 text-sm file:mr-3 file:h-7 file:rounded-md file:border-0 file:bg-accent file:px-3 file:font-medium file:text-primary",
							)}
							onChange={(event) => choose(event.target.files?.[0])}
						/>
					)}
				</Field>
			</DialogBody>
			<DialogButtons saving={change.isPending} submit="Save picture" />
		</form>
	);
}
