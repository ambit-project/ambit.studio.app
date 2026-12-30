import { StatusMark } from "#/components/data/StatusMark";
import { stageOf } from "#/features/leads/stages";

export function StageMark({ stage }: { stage: string }) {
	const { name, tone } = stageOf(stage);
	return <StatusMark tone={tone}>{name}</StatusMark>;
}
