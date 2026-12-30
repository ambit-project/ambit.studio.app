export const CURRENCIES = ["PLN", "EUR", "USD"] as const;

export type Currency = (typeof CURRENCIES)[number];

export const CURRENCY_OPTIONS = CURRENCIES.map((code) => ({ value: code, name: code }));
