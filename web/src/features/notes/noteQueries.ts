import { infiniteQueryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import { crmNoteCreate, crmNoteDelete, crmNotesList } from "#/api/generated/crm/endpoints";
import { NOTES } from "#/api/queryKeys";

/** The newest first. The next part starts after the last note, so a new one does not move it. */
export const notesQuery = (companyId: string) =>
	infiniteQueryOptions({
		queryKey: [...NOTES, companyId],
		queryFn: ({ pageParam, signal }) =>
			crmNotesList(
				{ companyId, sort: "createdAt", desc: true, pageSize: 10, after: pageParam },
				{ signal },
			),
		initialPageParam: undefined as string | undefined,
		getNextPageParam: ({ next }) => next ?? undefined,
	});

function useRefresh() {
	const queryClient = useQueryClient();
	return () => queryClient.invalidateQueries({ queryKey: NOTES });
}

export function useCreateNote(companyId: string) {
	return useMutation({
		mutationFn: (body: string) => crmNoteCreate({ companyId, body }),
		onSuccess: useRefresh(),
	});
}

export function useDeleteNote() {
	return useMutation({
		mutationFn: (id: string) => crmNoteDelete({ id }),
		onSettled: useRefresh(),
	});
}
