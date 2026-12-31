import { useQuery } from "@tanstack/react-query";
import { Link } from "@tanstack/react-router";
import type { ReactNode } from "react";
import { ApiError } from "#/api/ApiError";
import type { CrmCompaniesRow } from "#/api/generated/crm/models";
import { emailLink, phoneLink, websiteLink } from "#/components/data/ContactLinks";
import { DataState } from "#/components/data/DataState";
import { DetailRow } from "#/components/data/DetailRow";
import { day } from "#/components/data/dates";
import { Page } from "#/components/layout/Page";
import { Section } from "#/components/layout/Section";
import { ErrorAlert } from "#/components/messages/ErrorAlert";
import { buttonVariants } from "#/components/ui/button";
import { useCan } from "#/features/auth/authQueries";
import { ClientMark } from "#/features/companies/ClientMark";
import { ChangeCompanyDialog } from "#/features/companies/CompanyDialogs";
import { ResponsibleButton } from "#/features/companies/CompanyResponsible";
import { companyQuery, useAssignCompany } from "#/features/companies/companyQueries";
import { CompanyHistory } from "#/features/companies/history/CompanyHistory";
import { CompanyLogo, logoOf } from "#/features/companies/logo/CompanyLogo";
import { LogoButtons } from "#/features/companies/logo/LogoButtons";
import { useChangeLogo, useRemoveLogo } from "#/features/companies/logo/logoQueries";

type Props = {
	id: string;
	/** What other areas know about this company. */
	children: ReactNode;
};

export function CompanyPage({ id, children }: Props) {
	const company = useQuery(companyQuery(id));
	const canManage = useCan("companies.manage");
	const changeLogo = useChangeLogo(id);
	const removeLogo = useRemoveLogo(id);
	const assign = useAssignCompany();
	const logo = logoOf(company.data?.logoKey ?? null);
	// An address cut in half is not an identifier, which is a different refusal of the API.
	if (company.error instanceof ApiError && [400, 404].includes(company.error.status)) {
		return <NoCompany />;
	}
	return (
		<Page
			title={company.data?.name ?? "Company"}
			before={logo && <CompanyLogo picture={logo} />}
			beside={company.data && <ClientMark since={company.data.clientSince} />}
			actions={
				company.data && (
					<div className="flex flex-wrap gap-2">
						<CompanyHistory company={company.data} />
						{canManage && (
							<>
								<LogoButtons company={company.data} change={changeLogo} remove={removeLogo} />
								<ResponsibleButton company={company.data} assign={assign} />
								<ChangeCompanyDialog company={company.data} />
							</>
						)}
					</div>
				)
			}
			card
		>
			{removeLogo.error && <ErrorAlert error={removeLogo.error} />}
			{assign.error && <ErrorAlert error={assign.error} />}
			<DataState query={company}>
				{(loaded) => (
					<div className="grid items-start gap-4 lg:grid-cols-[17.5rem_1fr]">
						<Details company={loaded} />
						<div className="grid min-w-0 gap-4">{children}</div>
					</div>
				)}
			</DataState>
		</Page>
	);
}

function Details({ company }: { company: CrmCompaniesRow }) {
	return (
		<Section title="Details">
			<dl className="grid gap-2">
				<DetailRow name="Responsible">
					{company.responsibleName ?? <span className="text-muted-foreground">Nobody</span>}
				</DetailRow>
				<DetailRow name="Tax number">
					{company.taxId && <span className="font-mono text-xs">{company.taxId}</span>}
				</DetailRow>
				<DetailRow name="Country">{company.countryName}</DetailRow>
				<DetailRow name="Industry">{company.industryName}</DetailRow>
				<DetailRow name="Employees">
					{company.sizeName && <span className="font-mono text-xs">{company.sizeName}</span>}
				</DetailRow>
				<DetailRow name="Phone">{phoneLink(company.phone)}</DetailRow>
				<DetailRow name="Email">{emailLink(company.email)}</DetailRow>
				<DetailRow name="Website">{websiteLink(company.website)}</DetailRow>
				<DetailRow name="Address">{company.address}</DetailRow>
				<DetailRow name="Added">
					<time dateTime={company.createdAt} className="font-mono text-xs">
						{day(company.createdAt)}
					</time>
				</DetailRow>
			</dl>
		</Section>
	);
}

function NoCompany() {
	return (
		<Page title="There is no such company" card>
			<Link
				to="/companies"
				className={buttonVariants({ variant: "outline", className: "justify-self-start" })}
			>
				Go to companies
			</Link>
		</Page>
	);
}
