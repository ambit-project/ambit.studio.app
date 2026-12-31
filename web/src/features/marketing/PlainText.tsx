import { splitLinks } from "#/features/marketing/links";

/** What somebody typed, with its lines. Nothing in it is treated as HTML. */
export function PlainText({ children }: { children: string }) {
	return (
		<p className="wrap-anywhere whitespace-pre-line">
			{splitLinks(children).map(({ text, link, start }) =>
				link ? (
					<a
						key={start}
						href={text}
						target="_blank"
						rel="noreferrer"
						className="font-medium underline underline-offset-4"
					>
						{text}
					</a>
				) : (
					text
				),
			)}
		</p>
	);
}
