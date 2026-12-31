import { FileDown } from "lucide-react";
import type { CrmOffersRow } from "#/api/generated/crm/models";

/** The PDF is drawn in the background after approving. The page asks again until it is ready. */
export function OfferPdf({ offer: { id, pdfStatus, pdfError } }: { offer: CrmOffersRow }) {
	return (
		<span role="status">
			{pdfStatus === "ready" ? (
				<a
					href={`/api/crm/offer-files/${id}`}
					download
					className="inline-flex items-center gap-1.5 font-medium text-foreground underline-offset-4 hover:underline"
				>
					<FileDown aria-hidden className="size-4" />
					Download PDF
				</a>
			) : pdfStatus === "failed" ? (
				<span className="text-destructive">{pdfError}</span>
			) : (
				<span className="text-muted-foreground">Being prepared…</span>
			)}
		</span>
	);
}
