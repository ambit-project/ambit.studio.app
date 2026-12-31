const LINK = "text-foreground underline-offset-4 hover:underline";

/** Nothing when there is no number, so the place around decides what to show. */
export const phoneLink = (phone: string | null) =>
	phone && (
		<a href={`tel:${phone.replace(/[^\d+]/g, "")}`} className={`${LINK} font-mono text-xs`}>
			{phone}
		</a>
	);

/** The database lets in only http and https. */
export const websiteLink = (website: string | null) =>
	website && (
		<a href={website} target="_blank" rel="noreferrer" className={`${LINK} wrap-anywhere`}>
			{website.replace(/^https?:\/\//, "").replace(/\/$/, "")}
		</a>
	);

export const emailLink = (email: string | null) =>
	email && (
		<a href={`mailto:${email}`} className={LINK}>
			{email}
		</a>
	);
