--liquibase formatted sql

--changeset studio:procedure-billing-app-drafts-prepare runOnChange:true splitStatements:false stripComments:false
--comment: A draft for each client and currency from everything that waits, in one statement. Only what was charged until a given day, and
--comment: only for one client when somebody wants it.
set local role app_owner;

create or replace procedure billing_app.drafts_prepare(
    out p_drafts_count integer, p_until date default null, p_client_id uuid default null)
    language plpgsql
    security definer
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_actor_id uuid := auth_internal.require_permission('billing.manage');
    v_until date := coalesce(p_until, billing.today());
    v_drafts uuid[];
begin
    -- Two people at once: the second waits here, and then its next statement no longer finds what the first has taken.
    perform 1
    from billing.clients as c
    where (p_client_id is null or c.id = p_client_id)
      and exists (select from billing.charges as h where h.client_id = c.id)
    order by c.id
    for update;

    with waiting as (
        select h.id, h.client_id, h.currency_code, h.net_price, h.charged_at, billing.charge_text(h) as description,
               -- Abroad the buyer accounts for VAT. The accountant can change it in the draft.
               case when c.country_code = 'PL' then '23' else 'np' end as vat_code
        from billing.waiting_charges() as h
        join billing.clients as c on c.id = h.client_id
        where (p_client_id is null or h.client_id = p_client_id)
          and (h.charged_at at time zone 'Europe/Warsaw')::date <= v_until
    ), drafts as (
        insert into billing.invoices (client_id, currency_code, created_by)
        select distinct w.client_id, w.currency_code, v_actor_id from waiting as w
        returning id, client_id, currency_code
    ), lines as (
        insert into billing.invoice_lines (invoice_id, position, charge_id, description, quantity, unit_price, vat_code, net)
        select d.id, row_number() over (partition by d.id order by w.charged_at, w.id), w.id, w.description, 1, w.net_price,
               w.vat_code, round(w.net_price, 2)
        from waiting as w
        join drafts as d using (client_id, currency_code)
    )
    select coalesce(array_agg(d.id), '{}') into v_drafts from drafts as d;

    perform billing.draft_recalculate(d.id) from unnest(v_drafts) as d (id);
    p_drafts_count := cardinality(v_drafts);
end
$$;
comment on procedure billing_app.drafts_prepare is 'Makes one draft of an invoice for each client and currency, from all charges
    that wait. until takes only those from this day or earlier, and today is used when it is left out. clientId limits it to one
    client. VAT is 23% for a client in Poland and not charged for others, and can be changed in the draft. draftsCount says how
    many were made, also zero.';

reset role;
