import { cn } from "cn";
import { type DragEvent, useEffect, useState } from "react";

const hasFiles = ({ dataTransfer }: { dataTransfer: DataTransfer | null }) =>
	dataTransfer?.types.includes("Files") ?? false;

/** Only for a mouse. With a keyboard or on a phone, the button above does the same. */
export function DropPlace({ onAdd }: { onAdd: (files: Iterable<File>) => void }) {
	const [over, setOver] = useState(false);

	// A file dropped next to this place would open instead of the page.
	useEffect(() => {
		const ignore = (event: globalThis.DragEvent) => hasFiles(event) && event.preventDefault();
		window.addEventListener("dragover", ignore);
		window.addEventListener("drop", ignore);
		return () => {
			window.removeEventListener("dragover", ignore);
			window.removeEventListener("drop", ignore);
		};
	}, []);

	return (
		<section
			aria-label="Drop files"
			className={cn(
				"rounded-lg border border-dashed px-4 py-5 text-center text-muted-foreground transition-colors duration-100",
				over && "border-ring bg-accent text-foreground",
			)}
			onDragOver={(event: DragEvent) => hasFiles(event) && setOver(true)}
			onDragLeave={() => setOver(false)}
			onDrop={(event: DragEvent) => {
				setOver(false);
				if (hasFiles(event)) {
					onAdd([...event.dataTransfer.files]);
				}
			}}
		>
			<span className="pointer-coarse:hidden">Drop files here. </span>
			PNG, JPEG or PDF, up to 10 MB each and 10 for one request.
		</section>
	);
}
