import { Trash2 } from "lucide-react";
import { useState } from "react";
import { ConfirmDialog } from "#/components/forms/ConfirmDialog";
import { Button } from "#/components/ui/button";

type Props = { what: "file" | "link"; name: string; busy: boolean; onDelete: () => void };

export function DeleteButton({ what, name, busy, onDelete }: Props) {
	const [asking, setAsking] = useState(false);
	return (
		<>
			<Button
				variant="ghost"
				size="icon"
				aria-label={`Delete ${name}`}
				disabled={busy}
				focusableWhenDisabled
				onClick={() => setAsking(true)}
			>
				<Trash2 aria-hidden />
			</Button>
			<ConfirmDialog
				open={asking}
				title={`Delete this ${what}?`}
				keep={`Keep the ${what}`}
				confirm={`Delete ${what}`}
				onKeep={() => setAsking(false)}
				onConfirm={() => {
					setAsking(false);
					onDelete();
				}}
			>
				<span className="wrap-anywhere">{name}</span> will be deleted for good.
			</ConfirmDialog>
		</>
	);
}
