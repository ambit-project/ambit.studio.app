import { RefreshCw } from "lucide-react";
import type { DeliveryRenewalsRow } from "#/api/generated/delivery/models";
import { Button } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { useServiceSteps } from "#/features/projects/services/useServiceSteps";

/** A button for each row, or nothing for somebody who may only look. */
export function useRenewButton() {
	const canManage = useCan("projects.manage");
	const { take, message, windows } = useServiceSteps();
	const button = canManage
		? (service: DeliveryRenewalsRow) => (
				<Button
					variant="outline"
					size="sm"
					aria-label={`Renew ${service.name}, ${service.clientName}`}
					onClick={() => take(service, "renew")}
				>
					<RefreshCw aria-hidden />
					Renew
				</Button>
			)
		: undefined;
	return { button, message, windows };
}
