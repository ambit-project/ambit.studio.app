import { useRouter } from "@tanstack/react-router";
import { ErrorAlert } from "#/components/ErrorAlert";
import { Page } from "#/components/Page";
import { Button } from "#/components/ui/button";

export function FailurePage({ error }: { error: unknown }) {
	const router = useRouter();
	return (
		<Page title="This page could not be loaded" card>
			<ErrorAlert error={error}>
				<Button variant="outline" className="text-foreground" onClick={() => router.invalidate()}>
					Try again
				</Button>
			</ErrorAlert>
		</Page>
	);
}
