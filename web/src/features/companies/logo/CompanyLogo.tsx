import { cn } from "cn";

type Props = {
	/** The address of the picture. */
	picture: string;
	className?: string;
};

/** On white also in the dark theme, because logos are made for paper. Decoration, because the name is next to it. */
export function CompanyLogo({ picture, className }: Props) {
	return (
		<img
			key={picture}
			src={picture}
			alt=""
			decoding="async"
			className={cn("h-10 max-w-32 rounded-md border bg-white object-contain p-1", className)}
		/>
	);
}

/** A new logo has a new key, so the browser may keep the old address for ever. */
export const logoOf = (key: string | null) => (key ? `/api/crm/company-logos/${key}` : undefined);
