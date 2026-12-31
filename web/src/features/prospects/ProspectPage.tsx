import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { ApiError } from "#/api/ApiError";
import type { PresalesProspectsRow } from "#/api/generated/presales/models";
import { websiteLink } from "#/components/data/ContactLinks";
import { DataState } from "#/components/data/DataState";
import { DetailRow } from "#/components/data/DetailRow";
import { dayAndTime } from "#/components/data/dates";
import { Page } from "#/components/layout/Page";
import { Section } from "#/components/layout/Section";
import { buttonVariants } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { ProspectHistory } from "#/features/prospects/history/ProspectHistory";
import { ProspectStatus, TemperatureMark } from "#/features/prospects/ProspectMarks";
import { prospectQuery } from "#/features/prospects/prospectQueries";
import { SimilarCompanies } from "#/features/prospects/SimilarCompanies";
import { ProspectActions } from "#/features/prospects/steps/ProspectActions";
import { useProspectSteps } from "#/features/prospects/steps/useProspectSteps";
import { useViewer } from "#/features/prospects/useViewer";

export function ProspectPage({ id }: { id: string }) {
	const prospect = useQuery(prospectQuery(id));
	const { data } = prospect;
	const steps = useProspectSteps(data);
	const viewer = useViewer();
	const seesCompanies = useCan("crm.view");
	// An address cut in half is not an identifier, which is a different refusal of the API.
	if (prospect.error instanceof ApiError && [400, 404].includes(prospect.error.status)) {
		return <NoProspect />;
	}
	return (
		<Page
			title={data?.name ?? "Prospect"}
			beside={
				data && (
					<span className="flex flex-wrap gap-1.5">
						<TemperatureMark temperature={data.temperature} />
						<ProspectStatus status={data.status} />
					</span>
				)
			}
			actions={
				data && (
					<div className="flex flex-wrap gap-2">
						<ProspectHistory prospect={data} />
						<ProspectActions
							prospect={data}
							viewer={viewer}
							busy={steps.busy}
							onStep={steps.take}
						/>
					</div>
				)
			}
			card
		>
			{steps.message}
			<DataState query={prospect}>
				{(loaded) => (
					<div className="grid items-start gap-4 lg:grid-cols-[17.5rem_1fr]">
						<Details prospect={loaded} seesCompanies={seesCompanies} />
						<div className="grid min-w-0 gap-4">
							{loaded.rejectedReason && (
								<Section title="Why it was rejected">
									<p className="wrap-anywhere whitespace-pre-line">{loaded.rejectedReason}</p>
								</Section>
							)}
							<Section title="Note">
								{loaded.note ? (
									<p className="wrap-anywhere whitespace-pre-line">{loaded.note}</p>
								) : (
									<p className="text-muted-foreground">No note.</p>
								)}
							</Section>
							{seesCompanies && loaded.isOpen && <SimilarCompanies prospectId={loaded.id} />}
						</div>
					</div>
				)}
			</DataState>
			{steps.windows}
		</Page>
	);
}

type DetailsProps = { prospect: PresalesProspectsRow; seesCompanies: boolean };

function Details({ prospect, seesCompanies }: DetailsProps) {
	const { taxId, website, takerName, companyId, createdByName, createdAt } = prospect;
	return (
		<Section title="Details">
			<dl className="grid gap-2">
				<DetailRow name="Tax number">
					{taxId && <span className="font-mono text-xs">{taxId}</span>}
				</DetailRow>
				<DetailRow name="Website">{websiteLink(website)}</DetailRow>
				<DetailRow name="Taken by">
					{takerName ?? <span className="text-muted-foreground">Nobody yet</span>}
				</DetailRow>
				{companyId && seesCompanies && (
					<DetailRow name="Company">
						<Link
							to="/companies/$companyId"
							params={{ companyId }}
							className="font-medium underline underline-offset-4"
						>
							Open the company
						</Link>
					</DetailRow>
				)}
				<DetailRow name="Added by">{createdByName}</DetailRow>
				<DetailRow name="Added">
					<time dateTime={createdAt}>{dayAndTime(createdAt)}</time>
				</DetailRow>
			</dl>
		</Section>
	);
}

function NoProspect() {
	return (
		<Page title="There is no such prospect" card>
			<Link
				to="/prospects"
				className={buttonVariants({ variant: "outline", className: "justify-self-start" })}
			>
				Go to prospects
			</Link>
		</Page>
	);
}
