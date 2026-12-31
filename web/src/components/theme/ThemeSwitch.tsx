import { Switch } from "@base-ui/react/switch";
import { Moon, Sun } from "lucide-react";
import { useDarkTheme } from "#/components/theme/useTheme";

/** Light or dark with one click. */
export function ThemeSwitch() {
	const [isDark, setDark] = useDarkTheme();
	return (
		<Switch.Root
			checked={isDark}
			onCheckedChange={setDark}
			aria-label="Dark theme"
			className="relative mx-1.5 flex h-6.5 w-12 shrink-0 cursor-pointer items-center justify-between rounded-full border border-line bg-well px-1.5 text-muted-foreground"
		>
			<Sun className="size-3" aria-hidden />
			<Moon className="size-3" aria-hidden />
			<Switch.Thumb className="absolute left-0.5 grid size-5 place-items-center rounded-full bg-primary text-primary-foreground transition-transform duration-150 data-checked:translate-x-5.5">
				{isDark ? <Moon className="size-3" aria-hidden /> : <Sun className="size-3" aria-hidden />}
			</Switch.Thumb>
		</Switch.Root>
	);
}
