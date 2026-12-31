import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { CircleCheck, CircleX, RotateCcw } from "lucide-react";
import type { ReactNode } from "react";
import { ApiError } from "#/api/ApiError";
import type { CrmLeadsRow } from "#/api/generated/crm/models";
import { DataState } from "#/components/data/DataState";
import { DetailRow } from "#/components/data/DetailRow";
import { day } from "#/components/data/dates";
import { money } from "#/components/data/money";
import { Page } from "#/components/layout/Page";
import { Section } from "#/components/layout/Section";
import { Button, buttonVariants } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { AssignLeadDialog, ChangeLeadDialog } from "#/features/leads/forms/LeadDialogs";
import { LeadHistory } from "#/features/leads/history/LeadHistory";
import { leadQuery, type Step } from "#/features/leads/leadQueries";
import { NextStep } from "#/features/leads/NextStep";
import { StageMark } from "#/features/leads/StageMark";
import { LeadStages } from "#/features/leads/steps/LeadStages";
import { useLeadSteps } from "#/features/leads/steps/useLeadSteps";

type Props = {
	id: string;
	/** What other areas know about this lead. */
	children: (lead: CrmLeadsRow) => ReactNode;
};

export function LeadPage({ id, children }: Props) {
	const lead = useQuery(leadQuery(id));
	const steps = useLeadSteps();
	const canManage = useCan("leads.manage");
	// An address cut in half is not an identifier, which is a different refusal of the API.
	if (lead.error instanceof ApiError && [400, 404].includes(lead.error.status)) {
		return <NoLead />;
	}
	const { data } = lead;
	const take = data && canManage ? (step: Step) => steps.take(data, step) : undefined;
	return (
		<Page
			title={data?.title ?? "Lead"}
			beside={data && <StageMark stage={data.stage} />}
			actions={
				data && (
					<div className="flex flex-wrap gap-2">
						<LeadHistory lead={data} />
						{take && <Actions lead={data} onStep={take} />}
					</div>
				)
			}
			card
		>
			{steps.message}
			<DataState query={lead}>
				{(loaded) => (
					<div className="grid items-start gap-4 lg:grid-cols-[22rem_1fr]">
						<Details lead={loaded} />
						<div className="grid min-w-0 gap-4">
							<LeadStages lead={loaded} busy={steps.moving !== undefined} onStep={take} />
							{children(loaded)}
						</div>
					</div>
				)}
			</DataState>
			{steps.windows}
		</Page>
	);
}

function Actions({ lead, onStep }: { lead: CrmLeadsRow; onStep: (step: Step) => void }) {
	const canGive = useCan("leads.all");
	return (
		<>
			{lead.closedAt ? (
				<Button variant="outline" onClick={() => onStep("reopen")}>
					<RotateCcw aria-hidden />
					Open again
				</Button>
			) : (
				<>
					<ChangeLeadDialog lead={lead} />
					{canGive && <AssignLeadDialog lead={lead} />}
					<Button variant="outline" onClick={() => onStep("lost")}>
						<CircleX aria-hidden />
						Lost
					</Button>
					<Button onClick={() => onStep("won")}>
						<CircleCheck aria-hidden />
						Won
					</Button>
				</>
			)}
		</>
	);
}

function Details({ lead }: { lead: CrmLeadsRow }) {
	return (
		<Section title="Details">
			<dl className="grid gap-2">
				<DetailRow name="Company">
					<Link
						to="/companies/$companyId"
						params={{ companyId: lead.companyId }}
						className="font-medium text-foreground underline-offset-4 hover:underline"
					>
						{lead.companyName}
					</Link>
				</DetailRow>
				<DetailRow name="Net value">
					<span className="font-mono text-xs">{money(lead.estimatedValue, lead.currencyCode)}</span>
				</DetailRow>
				<DetailRow name="Owner">{lead.ownerName}</DetailRow>
				{!lead.closedAt && (
					<DetailRow name="Next step">
						<NextStep lead={lead} />
					</DetailRow>
				)}
				{lead.lostReason && <DetailRow name="Lost because">{lead.lostReason}</DetailRow>}
				<DetailRow name="Added">
					<time dateTime={lead.createdAt} className="font-mono text-xs">
						{day(lead.createdAt)}
					</time>
				</DetailRow>
				{lead.closedAt && (
					<DetailRow name="Closed">
						<time dateTime={lead.closedAt} className="font-mono text-xs">
							{day(lead.closedAt)}
						</time>
					</DetailRow>
				)}
			</dl>
		</Section>
	);
}

/** Also when it belongs to somebody else: the database does not say that it exists. */
function NoLead() {
	return (
		<Page title="There is no such lead" card>
			<p>It may also belong to somebody else.</p>
			<Link
				to="/leads"
				className={buttonVariants({ variant: "outline", className: "justify-self-start" })}
			>
				Go to leads
			</Link>
		</Page>
	);
}
