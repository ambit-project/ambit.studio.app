import { useMutation, useQueryClient } from "@tanstack/react-query";
import { request } from "#/api/client";
import { crmCompanyLogoRemove } from "#/api/generated/crm/endpoints";
import { COMPANIES } from "#/api/queryKeys";

function useRefresh() {
	const queryClient = useQueryClient();
	return () => queryClient.invalidateQueries({ queryKey: COMPANIES });
}

/** Files are not in the contract of the database, so the generated client does not know this address. */
export function useChangeLogo(companyId: string) {
	return useMutation({
		mutationFn: (content: string) =>
			request<void>(`/api/crm/company-logos/${companyId}`, {
				method: "PUT",
				headers: { "Content-Type": "application/json" },
				body: JSON.stringify({ content }),
			}),
		onSuccess: useRefresh(),
	});
}

export function useRemoveLogo(companyId: string) {
	return useMutation({
		mutationFn: () => crmCompanyLogoRemove({ companyId }),
		onSettled: useRefresh(),
	});
}
