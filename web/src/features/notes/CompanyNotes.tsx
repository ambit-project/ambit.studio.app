import { useInfiniteQuery } from "@tanstack/react-query";
import { Trash2 } from "lucide-react";
import { useRef, useState } from "react";
import type { CrmNotesRow } from "#/api/generated/crm/models";
import { placeErrors } from "#/api/placeErrors";
import { DataState } from "#/components/data/DataState";
import { dayAndTime } from "#/components/data/dates";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { SubmitButton } from "#/components/forms/SubmitButton";
import { Section } from "#/components/layout/Section";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { Button } from "#/components/ui/button";
import { CONTROL } from "#/components/ui/control";
import { useCan, useMe } from "#/features/auth/authQueries";
import { notesQuery, useCreateNote, useDeleteNote } from "#/features/notes/noteQueries";

export function CompanyNotes({ companyId }: { companyId: string }) {
	const notes = useInfiniteQuery(notesQuery(companyId));
	const remove = useDeleteNote();
	const [chosen, setChosen] = useState<CrmNotesRow>();
	const canWrite = useCan("companies.manage");
	const canDeleteAll = useCan("leads.all");
	const me = useMe();
	return (
		<Section title="Notes">
			{canWrite && <NewNote companyId={companyId} />}
			{remove.error && <ErrorAlert error={remove.error} />}
			<DataState
				query={notes}
				isEmpty={({ pages }) => pages[0]?.items.length === 0}
				empty={<p>There are no notes yet.</p>}
			>
				{({ pages }) => (
					<ul aria-label="Notes" className="grid">
						{pages
							.flatMap(({ items }) => items)
							.map((note) => (
								<li key={note.id} className="border-b py-3 first:pt-0 last:border-b-0 last:pb-0">
									<div className="flex min-h-7 items-center gap-2">
										<p className="mr-auto flex flex-wrap items-baseline gap-x-2">
											<span className="font-semibold">{note.authorName}</span>
											<time
												dateTime={note.createdAt}
												className="font-mono text-xs text-muted-foreground"
											>
												{dayAndTime(note.createdAt)}
											</time>
										</p>
										{canWrite && (canDeleteAll || note.authorId === me.id) && (
											<Button
												variant="ghost"
												size="icon-sm"
												className="max-md:size-10"
												aria-label={`Delete the note of ${note.authorName}, ${dayAndTime(note.createdAt)}`}
												onClick={() => {
													remove.reset();
													setChosen(note);
												}}
											>
												<Trash2 aria-hidden />
											</Button>
										)}
									</div>
									<p className="wrap-anywhere whitespace-pre-line">{note.body}</p>
								</li>
							))}
					</ul>
				)}
			</DataState>
			{notes.hasNextPage && (
				<Button
					variant="outline"
					className="justify-self-start"
					disabled={notes.isFetchingNextPage}
					focusableWhenDisabled
					onClick={() => notes.fetchNextPage()}
				>
					Show older notes
				</Button>
			)}
			<ConfirmDialog
				open={chosen !== undefined}
				title="Delete this note?"
				keep="Keep"
				confirm="Delete"
				onKeep={() => setChosen(undefined)}
				onConfirm={() => {
					setChosen(undefined);
					if (chosen) {
						remove.mutate(chosen.id);
					}
				}}
			>
				It will disappear for everybody. It cannot be undone.
			</ConfirmDialog>
		</Section>
	);
}

function NewNote({ companyId }: { companyId: string }) {
	const create = useCreateNote(companyId);
	const [body, setBody] = useState("");
	const text = useRef<HTMLTextAreaElement>(null);
	const refused = placeErrors(create.error, ["body"]);
	return (
		<form
			noValidate
			className="grid gap-2"
			onSubmit={(event) => {
				event.preventDefault();
				if (!create.isPending) {
					create.mutate(body, {
						onSuccess: () => setBody(""),
						onError: () => text.current?.focus(),
					});
				}
			}}
		>
			{refused.rest != null && <ErrorAlert error={refused.rest} />}
			<textarea
				ref={text}
				aria-label="New note"
				placeholder="What was agreed, what to remember"
				rows={2}
				value={body}
				// What is being saved would be cleared together with what was added in the meantime.
				readOnly={create.isPending}
				onChange={(event) => setBody(event.target.value)}
				aria-invalid={refused.texts.body ? true : undefined}
				aria-describedby={refused.texts.body ? "new-note-error" : undefined}
				className={`${CONTROL} h-auto min-h-16 py-1.5 placeholder:text-muted-foreground`}
			/>
			{refused.texts.body && (
				<p id="new-note-error" className="font-medium text-destructive">
					{refused.texts.body}
				</p>
			)}
			<SubmitButton variant="outline" className="justify-self-start" saving={create.isPending}>
				Add note
			</SubmitButton>
		</form>
	);
}
