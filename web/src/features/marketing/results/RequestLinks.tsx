import { useQuery } from "@tanstack/react-query";
import { Link2, Plus } from "lucide-react";
import type { MarketingRequestsRow } from "#/api/generated/marketing/models";
import { DataState } from "#/components/data/DataState";
import { DialogForm } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { Section } from "#/components/layout/Section";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { Button } from "#/components/ui/button";
import type { Viewer } from "#/features/marketing/requests";
import { DeleteButton } from "#/features/marketing/results/DeleteButton";
import { ResultRow } from "#/features/marketing/results/ResultRow";
import { linksQuery, useAddLink, useDeleteLink } from "#/features/marketing/results/resultQueries";
import { canAddLinks, canDeleteLink, siteOf } from "#/features/marketing/results/results";

type Props = { request: MarketingRequestsRow; viewer: Viewer };

/** Posts and pages that came out of the request. Not there at all when there is nothing to see or to do. */
export function RequestLinks({ request, viewer }: Props) {
	const links = useQuery(linksQuery(request.id));
	const remove = useDeleteLink();
	const canAdd = canAddLinks(request, viewer);
	if (!canAdd && !links.error && !remove.error && !links.data?.items.length) {
		return null;
	}
	return (
		<Section title="Links" action={canAdd && <AddLinkDialog requestId={request.id} />}>
			{remove.error && <ErrorAlert error={remove.error} />}
			<DataState query={links}>
				{({ items }) =>
					items.length === 0 ? (
						<p className="text-muted-foreground">No links to posts or pages yet.</p>
					) : (
						<ul aria-label="Links" className="grid gap-3">
							{items.map((link) => (
								<ResultRow
									key={link.id}
									icon={<Link2 aria-hidden />}
									fact={siteOf(link.address)}
									by={link.addedByName}
									at={link.createdAt}
									buttons={
										canDeleteLink(request, link, viewer) && (
											<DeleteButton
												what="link"
												name={link.label}
												busy={remove.isPending}
												onDelete={() => remove.mutate(link.id)}
											/>
										)
									}
								>
									<a
										href={link.address}
										target="_blank"
										rel="noreferrer"
										className="text-brand-strong underline underline-offset-4"
									>
										{link.label}
									</a>
								</ResultRow>
							))}
						</ul>
					)
				}
			</DataState>
		</Section>
	);
}

function AddLinkDialog({ requestId }: { requestId: string }) {
	const add = useAddLink();
	return (
		<FormDialog
			title="Add link"
			discardTitle="Discard this link?"
			onOpen={add.reset}
			trigger={
				<Button variant="outline" size="sm">
					<Plus aria-hidden />
					Add link
				</Button>
			}
		>
			{(close) => (
				<DialogForm
					fields={[
						{ name: "address", label: "Address", type: "url", inputMode: "url" },
						{ name: "label", label: "What it is" },
					]}
					values={{ address: "", label: "" }}
					submit="Add link"
					error={add.error}
					onSave={async (values) => {
						await add.mutateAsync({ requestId, ...values });
						close();
					}}
				/>
			)}
		</FormDialog>
	);
}
