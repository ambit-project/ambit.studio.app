import { Dialog } from "@base-ui/react/dialog";
import { useQuery } from "@tanstack/react-query";
import { Eye, FileText, Image, Plus } from "lucide-react";
import { type ReactNode, useRef } from "react";
import type {
	MarketingRequestFilesRow,
	MarketingRequestsRow,
} from "#/api/generated/marketing/models";
import { DataState } from "#/components/data/DataState";
import { DialogBody, DialogHeader } from "#/components/forms/FormDialog";
import { Section } from "#/components/layout/Section";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { Button } from "#/components/ui/button";
import type { Viewer } from "#/features/marketing/requests";
import { DeleteButton } from "#/features/marketing/results/DeleteButton";
import { DropPlace } from "#/features/marketing/results/DropPlace";
import { ResultRow } from "#/features/marketing/results/ResultRow";
import { fileAddress, filesQuery, useDeleteFile } from "#/features/marketing/results/resultQueries";
import {
	canChangeFiles,
	FILE_KINDS,
	fileKindName,
	isPicture,
	sizeText,
} from "#/features/marketing/results/results";
import { UploadList } from "#/features/marketing/results/UploadList";
import { useUploads } from "#/features/marketing/results/useUploads";

type Props = { request: MarketingRequestsRow; viewer: Viewer };

/** Files from the work. Not there at all when there is nothing to see or to do. */
export function RequestFiles({ request, viewer }: Props) {
	const files = useQuery(filesQuery(request.id));
	const remove = useDeleteFile();
	const { uploads, add, dismiss } = useUploads(request.id);
	const canChange = canChangeFiles(request, viewer);
	// Somebody whose file was refused must see why, also when the work has just been handed in.
	const isBusy = uploads.length > 0 || files.error || remove.error;
	if (!canChange && !isBusy && !files.data?.items.length) {
		return null;
	}
	return (
		<Section title="Files" action={canChange && <AddFilesButton onAdd={add} />}>
			{remove.error && <ErrorAlert error={remove.error} />}
			<DataState query={files}>
				{({ items }) =>
					items.length > 0 && (
						<ul aria-label="Files" className="grid gap-3">
							{items.map((file) => (
								<FileRow
									key={file.id}
									file={file}
									buttons={
										canChange && (
											<DeleteButton
												what="file"
												name={file.name}
												busy={remove.isPending}
												onDelete={() => remove.mutate(file.id)}
											/>
										)
									}
								/>
							))}
						</ul>
					)
				}
			</DataState>
			<UploadList uploads={uploads} onDismiss={dismiss} />
			{canChange && <DropPlace onAdd={add} />}
		</Section>
	);
}

function AddFilesButton({ onAdd }: { onAdd: (files: Iterable<File>) => void }) {
	const input = useRef<HTMLInputElement>(null);
	return (
		<>
			<input
				ref={input}
				type="file"
				multiple
				hidden
				accept={Object.keys(FILE_KINDS).join(",")}
				onChange={({ target }) => {
					onAdd([...(target.files ?? [])]);
					// So that the same file can be chosen again.
					target.value = "";
				}}
			/>
			<Button variant="outline" size="sm" onClick={() => input.current?.click()}>
				<Plus aria-hidden />
				Add files
			</Button>
		</>
	);
}

type RowProps = { file: MarketingRequestFilesRow; buttons: ReactNode };

function FileRow({ file, buttons }: RowProps) {
	const { id, requestId, name, contentType, size, addedByName, createdAt } = file;
	const address = fileAddress(requestId, id);
	const picture = isPicture(contentType);
	return (
		<ResultRow
			icon={picture ? <Image aria-hidden /> : <FileText aria-hidden />}
			fact={`${fileKindName(contentType)}, ${sizeText(size)}`}
			by={addedByName}
			at={createdAt}
			buttons={
				<>
					{picture && <Preview name={name} address={address} />}
					{buttons}
				</>
			}
		>
			<a href={address} download className="text-brand-strong underline underline-offset-4">
				{name}
			</a>
		</ResultRow>
	);
}

/** Only pictures, and only when somebody asks: each may have 10 MB. */
function Preview({ name, address }: { name: string; address: string }) {
	return (
		<Dialog.Root>
			<Dialog.Trigger
				render={<Button variant="ghost" size="icon" aria-label={`Preview ${name}`} />}
			>
				<Eye aria-hidden />
			</Dialog.Trigger>
			<Dialog.Portal>
				<Dialog.Backdrop className="fixed inset-0 z-20 bg-overlay" />
				<Dialog.Popup className="fixed top-1/2 left-1/2 z-20 flex max-h-[calc(100dvh-2rem)] w-[calc(100%-2rem)] max-w-240 -translate-1/2 flex-col rounded-xl border bg-popover shadow-dialog outline-none">
					<DialogHeader title={name} />
					<DialogBody>
						<img
							src={address}
							alt={name}
							className="max-h-[calc(100dvh-8rem)] max-w-full justify-self-center object-contain"
						/>
					</DialogBody>
				</Dialog.Popup>
			</Dialog.Portal>
		</Dialog.Root>
	);
}
