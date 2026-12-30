import { useState } from "react";

/**
 * The data from the moment a window opened. What comes later from the background does not change it, because an old text
 * sent with a new version would silently take back a change of somebody else.
 */
export function useOpened<Data>(current: Data, read: () => Promise<Data>) {
	const [opened, setOpened] = useState(current);
	const [loading, setLoading] = useState(false);
	return {
		opened,
		loading,
		/** Takes the newest data. Says whether it has come. */
		load: async () => {
			setLoading(true);
			try {
				setOpened(await read());
				return true;
			} catch {
				return false;
			} finally {
				setLoading(false);
			}
		},
	};
}
