import { Trash2 } from "lucide-react";
import type { CrmCompaniesRow } from "#/api/generated/crm/models";
import { PictureDialog } from "#/components/forms/PictureDialog";
import { Button } from "#/components/ui/button";
import { CompanyLogo, logoOf } from "#/features/companies/logo/CompanyLogo";
import type { useChangeLogo, useRemoveLogo } from "#/features/companies/logo/logoQueries";
import { shrinkLogo } from "#/features/companies/logo/shrinkLogo";

type Props = {
	company: CrmCompaniesRow;
	change: ReturnType<typeof useChangeLogo>;
	remove: ReturnType<typeof useRemoveLogo>;
};

export function LogoButtons({ company: { logoKey }, change, remove }: Props) {
	return (
		<>
			{logoKey && (
				<Button
					variant="outline"
					disabled={remove.isPending}
					focusableWhenDisabled
					onClick={() => remove.mutate()}
				>
					<Trash2 aria-hidden />
					Remove logo
				</Button>
			)}
			<PictureDialog
				what="logo"
				exists={logoKey !== null}
				hint="PNG, JPEG or WebP. It is printed on the first page of offers approved from now on."
				prepare={shrinkLogo}
				preview={(picture) => {
					const shown = picture ?? logoOf(logoKey);
					return shown && <CompanyLogo picture={shown} className="h-24 max-w-full" />;
				}}
				change={change}
			/>
		</>
	);
}
