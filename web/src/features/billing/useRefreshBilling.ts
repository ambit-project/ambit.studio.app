import { useQueryClient } from "@tanstack/react-query";
import { BILLING } from "#/api/queryKeys";

/** Charges, invoices and payments depend on each other, so all of it is read again. */
export function useRefreshBilling() {
	const queryClient = useQueryClient();
	return () => queryClient.invalidateQueries({ queryKey: BILLING });
}
