import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import { ApiError } from "#/api/ApiError";
import type { MarketingRequestsRow } from "#/api/generated/marketing/models";
import { DataState } from "#/components/data/DataState";
import { DetailRow } from "#/components/data/DetailRow";
import { dayAndTime } from "#/components/data/dates";
import { Page } from "#/components/layout/Page";
import { Section } from "#/components/layout/Section";
import { buttonVariants } from "#/components/ui/button";
import { DueDay } from "#/features/marketing/DueDay";
import { RequestHistory } from "#/features/marketing/history/RequestHistory";
import { PlainText } from "#/features/marketing/PlainText";
import { RequestMark } from "#/features/marketing/RequestMark";
import { requestQuery } from "#/features/marketing/requestQueries";
import { channelName, kindName } from "#/features/marketing/requests";
import { RequestFiles } from "#/features/marketing/results/RequestFiles";
import { RequestLinks } from "#/features/marketing/results/RequestLinks";
import { RequestActions } from "#/features/marketing/steps/RequestActions";
import { RequestStatuses } from "#/features/marketing/steps/RequestStatuses";
import { useRequestSteps } from "#/features/marketing/steps/useRequestSteps";
import { useViewer } from "#/features/marketing/useViewer";

export function RequestPage({ id }: { id: string }) {
	const request = useQuery(requestQuery(id));
	const { data } = request;
	const steps = useRequestSteps(data);
	const viewer = useViewer();
	// An address cut in half is not an identifier, which is a different refusal of the API.
	if (request.error instanceof ApiError && [400, 404].includes(request.error.status)) {
		return <NoRequest />;
	}
	return (
		<Page
			title={data?.title ?? "Request"}
			beside={data && <RequestMark status={data.status} />}
			actions={
				data && (
					<div className="flex flex-wrap gap-2">
						<RequestHistory request={data} />
						<RequestActions request={data} viewer={viewer} busy={steps.busy} onStep={steps.take} />
					</div>
				)
			}
			card
		>
			{steps.message}
			<DataState query={request}>
				{(loaded) => (
					<div className="grid items-start gap-4 lg:grid-cols-[17.5rem_1fr]">
						<Details request={loaded} />
						<div className="grid min-w-0 gap-4">
							<Section title="What is needed">
								{loaded.description ? (
									<PlainText>{loaded.description}</PlainText>
								) : (
									<p className="text-muted-foreground">No description.</p>
								)}
							</Section>
							<Section title="Result">
								{loaded.result ? (
									<PlainText>{loaded.result}</PlainText>
								) : (
									<p className="text-muted-foreground">Nothing has been sent for review yet.</p>
								)}
							</Section>
							{/* Files on their way belong to one request. */}
							<RequestFiles key={loaded.id} request={loaded} viewer={viewer} />
							<RequestLinks request={loaded} viewer={viewer} />
							<RequestStatuses requestId={loaded.id} />
						</div>
					</div>
				)}
			</DataState>
			{steps.windows}
		</Page>
	);
}

function Details({ request }: { request: MarketingRequestsRow }) {
	const { kind, channel, orderedByName, assigneeName, createdAt, closedAt } = request;
	return (
		<Section title="Details">
			<dl className="grid gap-2">
				<DetailRow name="Kind">{kindName(kind)}</DetailRow>
				{channel && <DetailRow name="Channel">{channelName(channel)}</DetailRow>}
				<DetailRow name="Due">
					<DueDay request={request} />
				</DetailRow>
				<DetailRow name="Ordered by">{orderedByName}</DetailRow>
				<DetailRow name="Assigned to">
					{assigneeName ?? <span className="text-muted-foreground">Nobody yet</span>}
				</DetailRow>
				<DetailRow name="Added">
					<time dateTime={createdAt}>{dayAndTime(createdAt)}</time>
				</DetailRow>
				{closedAt && (
					<DetailRow name="Closed">
						<time dateTime={closedAt}>{dayAndTime(closedAt)}</time>
					</DetailRow>
				)}
			</dl>
		</Section>
	);
}

function NoRequest() {
	return (
		<Page title="There is no such request" card>
			<Link
				to="/marketing"
				className={buttonVariants({ variant: "outline", className: "justify-self-start" })}
			>
				Go to requests
			</Link>
		</Page>
	);
}
