import { CircleAlert, RefreshCw } from "lucide-react";
import { useEffect, useRef } from "react";
import { Alert, AlertTitle } from "#/components/ui/alert";
import { Button } from "#/components/ui/button";

type Props = { loading: boolean; onLoad: () => void };

/** Somebody else saved first. Nothing typed is lost until the person decides. */
export function StaleNotice({ loading, onLoad }: Props) {
	const notice = useRef<HTMLDivElement>(null);
	// Not the button: Enter pressed again by habit would drop the text.
	useEffect(() => notice.current?.focus(), []);
	return (
		<Alert ref={notice} tabIndex={-1} className="border-warning-line bg-accent px-4 py-3">
			<CircleAlert className="text-warning-strong" aria-hidden />
			<AlertTitle>
				<strong>Someone changed this in the meantime.</strong> What you entered is still here.
				Loading the current data replaces it.
			</AlertTitle>
			<div className="col-start-2 mt-2">
				<Button variant="outline" disabled={loading} focusableWhenDisabled onClick={onLoad}>
					<RefreshCw aria-hidden />
					Load current data
				</Button>
			</div>
		</Alert>
	);
}
