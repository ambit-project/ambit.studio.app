import type {
	MarketingRequestLinksRow,
	MarketingRequestsRow,
} from "#/api/generated/marketing/models";
import type { Viewer } from "#/features/marketing/requests";

type Subject = Pick<MarketingRequestsRow, "status" | "assigneeId">;

const isMine = ({ assigneeId }: Subject, viewer: Viewer) =>
	viewer.works && assigneeId === viewer.id;

/** Files are a part of the work, so they are frozen when it is handed in. The database decides anyway. */
export const canChangeFiles = (request: Subject, viewer: Viewer) =>
	isMine(request, viewer) && request.status === "in_progress";

/** A post is often published only after it was accepted, so its link can come later. */
export const canAddLinks = (request: Subject, viewer: Viewer) =>
	isMine(request, viewer) && ["in_progress", "done"].includes(request.status);

export const canDeleteLink = (
	request: Subject,
	{ addedAfterDone }: Pick<MarketingRequestLinksRow, "addedAfterDone">,
	viewer: Viewer,
) => canAddLinks(request, viewer) && (request.status === "in_progress" || addedAfterDone);

/** The same as in marketing.request_files. */
export const FILE_KINDS = {
	"image/png": "PNG",
	"image/jpeg": "JPEG",
	"application/pdf": "PDF",
} as const;

export const fileKindName = (type: string) => FILE_KINDS[type as keyof typeof FILE_KINDS] ?? type;

export const isPicture = (type: string) => type.startsWith("image/");

export const MAX_BYTES = 10 * 1024 * 1024;

export function sizeText(bytes: number) {
	if (bytes < 1024) {
		return `${bytes} B`;
	}
	const kilobytes = bytes / 1024;
	return kilobytes < 1000 ? `${Math.round(kilobytes)} KB` : `${(kilobytes / 1024).toFixed(1)} MB`;
}

/** Where the link really goes. Letters that only look like others are shown in their technical form. */
export const siteOf = (address: string) =>
	URL.canParse(address) ? new URL(address).host : address;
