import { StatusMark } from "#/components/data/StatusMark";
import { statusOf } from "#/features/marketing/requests";

export function RequestMark({ status }: { status: string }) {
	const { name, tone } = statusOf(status);
	return <StatusMark tone={tone}>{name}</StatusMark>;
}
