/** For a demonstration. Set when the page is built, and empty otherwise. */
export const DEMO = {
	login: import.meta.env.VITE_SIGN_IN_LOGIN ?? "",
	password: import.meta.env.VITE_SIGN_IN_PASSWORD ?? "",
};

/** The administrator from the first start, and the sample people as in Studio.Seed. */
export const DEMO_PEOPLE = [
	{ login: "admin", name: "Administrator", role: "Accounts of people" },
	{ login: "ewa.lis", name: "Ewa Lis", role: "Sales manager, sees all leads" },
	{ login: "anna.nowak", name: "Anna Nowak", role: "Sales, sees own leads" },
	{ login: "piotr.zak", name: "Piotr Żak", role: "Sales, sees own leads" },
	{ login: "kasia.wrona", name: "Kasia Wrona", role: "Sales, sees own leads" },
	{ login: "lena.kos", name: "Lena Kos", role: "Finds companies for sales" },
	{ login: "tomek.sowa", name: "Tomek Sowa", role: "Delivery of projects" },
	{ login: "ola.maj", name: "Ola Maj", role: "Invoices and payments" },
	{ login: "iga.zajac", name: "Iga Zając", role: "Campaigns and posts" },
	{ login: "marta.krol", name: "Marta Król", role: "Accounts of people" },
];
