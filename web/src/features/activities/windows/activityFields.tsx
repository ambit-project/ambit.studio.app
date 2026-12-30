import { useQuery } from "@tanstack/react-query";
import { salesPeopleQuery } from "#/api/peopleQueries";
import { fromMomentField } from "#/components/data/dates";
import { SearchChoice } from "#/components/fields/SearchChoice";
import type { FieldControl, FormField } from "#/components/forms/DialogForm";
import { checkMoment, MomentField } from "#/components/moments/MomentField";
import { leadChoiceQuery } from "#/features/activities/activityQueries";
import { KINDS } from "#/features/activities/kinds";
import { useCan } from "#/features/auth/authQueries";

export type Name = "kind" | "title" | "startsAt" | "endsAt" | "leadId" | "assigneeId";

const ABOUT: FormField<Name>[] = [
	{ name: "title", label: "Title" },
	{
		name: "kind",
		label: "Kind",
		options: Object.entries(KINDS).map(([value, { name }]) => ({ value, name })),
	},
	{
		name: "startsAt",
		label: "Starts",
		check: checkMoment,
		render: (control) => <MomentField {...control} />,
	},
	{
		name: "endsAt",
		label: "Ends",
		check: checkMoment,
		render: (control, otherValue) => (
			<MomentField
				{...control}
				optional
				usualDay={() => {
					const start = otherValue("startsAt");
					return checkMoment(start) ? undefined : start.split("T")[0];
				}}
			/>
		),
	},
];

export const LEAD: FormField<Name> = {
	name: "leadId",
	label: "Lead",
	render: (control) => <LeadChoice {...control} />,
};

/** Only a sales manager gives work to somebody else. */
export function useActivityFields(present?: { value: string; name: string }): FormField<Name>[] {
	const canGive = useCan("leads.all");
	const people = useQuery({ ...salesPeopleQuery, enabled: canGive }).data;
	if (!canGive || !people) {
		return ABOUT;
	}
	// The present one may have left sales.
	const missing = present && !people.some(({ value }) => value === present.value);
	return [
		...ABOUT,
		{ name: "assigneeId", label: "Person", options: missing ? [present, ...people] : people },
	];
}

export const toRequest = ({ startsAt, endsAt, ...values }: Record<Name, string>) => ({
	...values,
	leadId: values.leadId || null,
	startsAt: fromMomentField(startsAt),
	endsAt: fromMomentField(endsAt),
});

function LeadChoice({ name, label, error, onChange }: FieldControl) {
	return (
		<SearchChoice
			name={name}
			label={label}
			error={error}
			placeholder="Name of the company"
			query={leadChoiceQuery}
			nameOf={({ title, companyName }) => `${title}, ${companyName}`}
			onChoose={(lead) => onChange(lead?.id ?? "")}
		>
			{({ title, companyName }) => (
				<span className="grid">
					<span className="font-semibold wrap-anywhere">{title}</span>
					<span className="wrap-anywhere text-muted-foreground">{companyName}</span>
				</span>
			)}
		</SearchChoice>
	);
}
