import { useRef, useState } from "react";
import { ACTION_KINDS, type ActionKind } from "#/components/data/actionKinds";
import { SuccessAlert } from "#/components/messages/SuccessAlert";
import { Button } from "#/components/ui/button";
import { type LogAbout, LogActionWindow } from "#/features/actions/LogActionWindow";

type Asked = { kind: ActionKind; about: LogAbout };

/** Writing down what has been done, from any place on a page. After it is the best moment to plan what is next. */
export function useActionLog(onPlan: (about: LogAbout) => void) {
	const [asked, setAsked] = useState<Asked>();
	const [logged, setLogged] = useState<Asked>();
	const opener = useRef<Element>(null);
	return {
		log: (kind: ActionKind, about: LogAbout) => {
			opener.current = document.activeElement;
			setLogged(undefined);
			setAsked({ kind, about });
		},
		message: logged && (
			<SuccessAlert>
				<span className="flex flex-wrap items-center gap-x-4 gap-y-2">
					{ACTION_KINDS[logged.kind].name} logged: {logged.about.companyName}.
					<Button
						variant="outline"
						size="sm"
						className="max-md:h-10"
						onClick={() => onPlan(logged.about)}
					>
						Plan next step
					</Button>
				</span>
			</SuccessAlert>
		),
		window: asked && (
			<LogActionWindow
				{...asked}
				onLogged={() => setLogged(asked)}
				onClose={() => setAsked(undefined)}
				finalFocus={() =>
					opener.current instanceof HTMLElement && opener.current.isConnected
						? opener.current
						: true
				}
			/>
		),
	};
}
