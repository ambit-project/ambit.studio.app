import { useQuery } from "@tanstack/react-query";
import { Building } from "lucide-react";
import { isStale } from "#/api/ApiError";
import type { BillingSellersRow } from "#/api/generated/billing/models";
import { DialogForm, type FormField } from "#/components/forms/DialogForm";
import { FormDialog } from "#/components/forms/FormDialog";
import { useOpened } from "#/components/forms/useOpened";
import { StaleNotice } from "#/components/messages/StaleNotice";
import { Button } from "#/components/ui/button";
import {
	sellerQuery,
	useChangeSeller,
	useReadSeller,
} from "#/features/billing/seller/sellerQueries";

const FIELDS: FormField<"name" | "taxId" | "address" | "bankAccount">[] = [
	{ name: "name", label: "Name" },
	{ name: "taxId", label: "Tax number (NIP)" },
	{ name: "address", label: "Address" },
	{ name: "bankAccount", label: "Bank account" },
];

/** Who sells, as on every invoice issued from now on. */
export function SellerDialog() {
	const seller = useQuery(sellerQuery);
	if (seller.data === undefined) {
		return null;
	}
	return (
		<FormDialog
			title="Our company"
			discardTitle="Discard the changes?"
			onOpen={() => {}}
			trigger={
				<Button variant="outline">
					<Building aria-hidden />
					Our company
				</Button>
			}
		>
			{(close) => <ChangeSeller seller={seller.data} onClose={close} />}
		</FormDialog>
	);
}

function ChangeSeller({
	seller,
	onClose,
}: {
	seller: BillingSellersRow | null;
	onClose: () => void;
}) {
	const change = useChangeSeller();
	const { opened, loading, load } = useOpened(seller, useReadSeller());
	const rowVersion = opened?.rowVersion ?? null;
	return (
		<DialogForm
			// Newer data starts the form again.
			key={rowVersion}
			fields={FIELDS}
			values={{
				name: opened?.name ?? "",
				taxId: opened?.taxId ?? "",
				address: opened?.address ?? "",
				bankAccount: opened?.bankAccount ?? "",
			}}
			submit="Save"
			error={change.error}
			notice={
				isStale(change.error) && (
					<StaleNotice loading={loading} onLoad={async () => (await load()) && change.reset()} />
				)
			}
			onSave={async (typed) => {
				await change.mutateAsync({ ...typed, rowVersion });
				onClose();
			}}
		/>
	);
}
