import { queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import { ApiError, type Problem } from "#/api/ApiError";
import { getAddRequestFileUrl, getReadRequestFileUrl } from "#/api/generated/gateway/endpoints";
import {
	marketingRequestFileDelete,
	marketingRequestFilesList,
	marketingRequestLinkAdd,
	marketingRequestLinkDelete,
	marketingRequestLinksList,
} from "#/api/generated/marketing/endpoints";
import type { MarketingRequestLinkAddRequest } from "#/api/generated/marketing/models";
import { MARKETING } from "#/api/queryKeys";

export const filesQuery = (requestId: string) =>
	queryOptions({
		queryKey: [...MARKETING, "files", requestId],
		queryFn: ({ signal }) =>
			marketingRequestFilesList({ requestId, sort: "id", pageSize: 200 }, { signal }),
	});

export const linksQuery = (requestId: string) =>
	queryOptions({
		queryKey: [...MARKETING, "links", requestId],
		queryFn: ({ signal }) =>
			marketingRequestLinksList({ requestId, sort: "id", pageSize: 200 }, { signal }),
	});

/** Also after a refusal: it often means that the page is out of date. */
export function useRefreshMarketing() {
	const queryClient = useQueryClient();
	return () => queryClient.invalidateQueries({ queryKey: MARKETING });
}

export function useAddLink() {
	return useMutation({
		mutationFn: (link: MarketingRequestLinkAddRequest) => marketingRequestLinkAdd(link),
		onSettled: useRefreshMarketing(),
	});
}

export function useDeleteLink() {
	return useMutation({
		mutationFn: (id: string) => marketingRequestLinkDelete({ id }),
		onSettled: useRefreshMarketing(),
	});
}

export function useDeleteFile() {
	return useMutation({
		mutationFn: (id: string) => marketingRequestFileDelete({ id }),
		onSettled: useRefreshMarketing(),
	});
}

/** Of the content, for a link or a picture. */
export const fileAddress = getReadRequestFileUrl;

/** Not with fetch, which does not say how much has already been sent. */
export function sendFile(requestId: string, file: File, onProgress: (part: number) => void) {
	return new Promise<void>((resolve, reject) => {
		const call = new XMLHttpRequest();
		call.open("POST", getAddRequestFileUrl(requestId, { name: file.name }));
		call.setRequestHeader("Content-Type", "application/octet-stream");
		call.upload.onprogress = ({ loaded, total }) => onProgress(total ? loaded / total : 0);
		call.onload = () =>
			call.status < 300 ? resolve() : reject(new ApiError(call.status, problemOf(call)));
		call.onerror = () => reject(new TypeError("The file was not sent."));
		call.send(file);
	});
}

function problemOf({ responseText }: XMLHttpRequest): Problem | null {
	try {
		return JSON.parse(responseText);
	} catch {
		return null;
	}
}
