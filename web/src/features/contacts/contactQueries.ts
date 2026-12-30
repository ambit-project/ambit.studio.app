import { queryOptions, useMutation, useQueryClient } from "@tanstack/react-query";
import {
	crmContactCreate,
	crmContactDelete,
	crmContactsGet,
	crmContactsList,
	crmContactUpdate,
} from "#/api/generated/crm/endpoints";
import type {
	CrmContactCreateRequest,
	CrmContactsRow,
	CrmContactUpdateRequest,
} from "#/api/generated/crm/models";
import { CONTACTS } from "#/api/queryKeys";

/** The most that one answer may have. Nobody has so many people in one company. */
const ALL = 200;

export const contactsQuery = (companyId: string) =>
	queryOptions({
		queryKey: [...CONTACTS, companyId],
		queryFn: ({ signal }) =>
			crmContactsList({ companyId, sort: "name", pageSize: ALL }, { signal }),
	});

export const readContact = (id: string) => crmContactsGet(id);

/** Also after a refusal: it often means that the list is out of date. */
function useRefresh() {
	const queryClient = useQueryClient();
	return () => queryClient.invalidateQueries({ queryKey: CONTACTS });
}

export function useCreateContact() {
	return useMutation({
		mutationFn: (data: CrmContactCreateRequest) => crmContactCreate(data),
		onSettled: useRefresh(),
	});
}

export function useChangeContact() {
	return useMutation({
		mutationFn: (data: CrmContactUpdateRequest) => crmContactUpdate(data),
		onSettled: useRefresh(),
	});
}

export function useDeleteContact() {
	return useMutation({
		mutationFn: ({ id, rowVersion }: Pick<CrmContactsRow, "id" | "rowVersion">) =>
			crmContactDelete({ id, rowVersion }),
		onSettled: useRefresh(),
	});
}
