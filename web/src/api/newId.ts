/** PostgreSQL cannot promise in its catalog that a procedure returns a value. What creates something always does. */
export const newId = ({ id }: { id: string | null }) => id as string;
