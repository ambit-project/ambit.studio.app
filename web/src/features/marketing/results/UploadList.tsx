import { CircleAlert, Upload as UploadIcon, X } from "lucide-react";
import { Button } from "#/components/ui/button";
import type { Upload } from "#/features/marketing/results/useUploads";

type Props = { uploads: Upload[]; onDismiss: (id: string) => void };

/** Each file has its own progress and its own error. */
export function UploadList({ uploads, onDismiss }: Props) {
	if (uploads.length === 0) {
		return null;
	}
	return (
		<ul aria-label="Files being sent" className="grid gap-3">
			{uploads.map(({ id, name, sent, error }) => (
				<li key={id} className="flex items-start gap-3">
					{error ? (
						<CircleAlert aria-hidden className="mt-0.5 size-4 shrink-0 text-destructive" />
					) : (
						<UploadIcon aria-hidden className="mt-0.5 size-4 shrink-0 text-muted-foreground" />
					)}
					<div className="grid min-w-0 flex-1 gap-1">
						<span className="wrap-anywhere">{name}</span>
						{error ? (
							<p role="alert" className="text-sm font-medium text-destructive">
								{error}
							</p>
						) : (
							<Progress name={name} part={sent} />
						)}
					</div>
					{error && (
						<Button
							variant="ghost"
							size="icon"
							aria-label={`Dismiss ${name}`}
							onClick={() => onDismiss(id)}
						>
							<X aria-hidden />
						</Button>
					)}
				</li>
			))}
		</ul>
	);
}

function Progress({ name, part }: { name: string; part: number }) {
	const percent = Math.round(part * 100);
	return (
		<div
			role="progressbar"
			aria-label={`Sending ${name}`}
			aria-valuenow={percent}
			aria-valuemin={0}
			aria-valuemax={100}
			className="h-1.5 overflow-hidden rounded-full bg-muted"
		>
			<div className="h-full bg-primary" style={{ width: `${percent}%` }} />
		</div>
	);
}
