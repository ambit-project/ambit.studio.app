import { StatusMark } from "#/components/data/StatusMark";
import { statusOf } from "#/features/projects/statuses";

export function ProjectMark({ status }: { status: string }) {
	const { name, tone } = statusOf(status);
	return <StatusMark tone={tone}>{name}</StatusMark>;
}
