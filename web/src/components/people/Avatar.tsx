import { cn } from "cn";
import { initialsOf } from "#/components/people/initials";

const SIZES = {
	small: "size-6 text-[0.65rem]",
	medium: "size-8 text-xs",
	large: "size-14 text-lg",
	preview: "size-32 text-4xl",
};

type Props = {
	name: string;
	size?: keyof typeof SIZES;
	/** For a company. People are round. */
	square?: boolean;
	/** The address of the picture, if there is one. */
	picture?: string;
};

/** Decoration next to the name, so a screen reader does not read it. */
export function Avatar({ name, size = "medium", square, picture }: Props) {
	return (
		<span
			aria-hidden
			className={cn(
				"relative grid shrink-0 place-items-center overflow-hidden rounded-full border font-medium select-none",
				SIZES[size],
				square
					? "rounded-md border-success-line bg-success-soft text-success-strong"
					: "border-warning-line bg-brand-soft text-brand-strong",
			)}
		>
			{initialsOf(name)}
			{/* Over the initials: they stay when the picture does not come. */}
			{picture && (
				<img
					key={picture}
					src={picture}
					alt=""
					decoding="async"
					className="absolute inset-0 size-full object-cover"
				/>
			)}
		</span>
	);
}

/** A new picture has a new key, so the browser may keep the old address for ever. */
export const pictureOf = (key: string | null) => (key ? `/api/avatars/${key}` : undefined);
