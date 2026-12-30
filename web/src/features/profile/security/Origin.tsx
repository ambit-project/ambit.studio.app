import { browserName } from "#/features/profile/browserName";

type Props = { browser: string | null; address: string | null };

/** The browser and the address. The whole text of the browser is there on hover. */
export function Origin({ browser, address }: Props) {
	return (
		<span className="flex flex-wrap items-baseline gap-x-2.5" title={browser ?? undefined}>
			<span className="font-semibold wrap-anywhere">{browserName(browser)}</span>
			<span className="font-mono text-xs wrap-anywhere text-muted-foreground">
				{address ?? "address not known"}
			</span>
		</span>
	);
}
