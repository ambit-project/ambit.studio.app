import { PictureDialog } from "#/components/forms/PictureDialog";
import { Avatar, pictureOf } from "#/components/people/Avatar";
import { cropPicture } from "#/features/profile/cropPicture";
import { useChangeAvatar } from "#/features/profile/profileQueries";

type Props = { person: { id: string; name: string; avatar: string | null } };

export function AvatarDialog({ person: { id, name, avatar } }: Props) {
	return (
		<PictureDialog
			what="picture"
			exists={avatar !== null}
			hint="JPEG, PNG or WebP. Only the middle is used, cut to a square."
			prepare={cropPicture}
			preview={(picture) => (
				<Avatar name={name} size="preview" picture={picture ?? pictureOf(avatar)} />
			)}
			change={useChangeAvatar(id)}
		/>
	);
}
