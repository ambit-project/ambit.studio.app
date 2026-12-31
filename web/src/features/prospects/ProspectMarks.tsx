import { StatusMark } from "#/components/data/StatusMark";
import { statusOf, temperatureOf } from "#/features/prospects/prospects";

export function ProspectStatus({ status }: { status: string }) {
	const { name, tone } = statusOf(status);
	return <StatusMark tone={tone}>{name}</StatusMark>;
}

export function TemperatureMark({ temperature }: { temperature: string }) {
	const { name, tone } = temperatureOf(temperature);
	return <StatusMark tone={tone}>{name}</StatusMark>;
}
