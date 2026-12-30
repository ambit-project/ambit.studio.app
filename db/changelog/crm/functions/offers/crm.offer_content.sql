--liquibase formatted sql

--changeset studio:function-crm-offer-content runOnChange:true splitStatements:false stripComments:false
--comment: Everything that is printed on an offer, as it is now. The template of the document uses these names, and
--comment: refuses a null, so what is missing is an empty text.
set local role app_owner;

create or replace function crm.offer_content(p_offer_id uuid) returns jsonb
    language sql
    stable
    set search_path = pg_catalog, pg_temp
as $$
    select jsonb_build_object(
        'number', o.number, 'title', l.title, 'approved_on', crm.today(), 'valid_until', o.valid_until,
        'currency_code', o.currency_code, 'net', o.net, 'seller_name', p.name,
        'company', jsonb_build_object('name', c.name, 'address', coalesce(c.address, ''), 'tax_id', coalesce(c.tax_id, '')),
        'lines', (
            select jsonb_agg(jsonb_build_object(
                'description', i.description, 'quantity', i.quantity, 'unit_price', i.unit_price, 'net', i.net) order by i.position)
            from crm.offer_lines as i
            where i.offer_id = o.id
        ))
    from crm.offers as o
    join crm.leads as l on l.id = o.lead_id
    join crm.companies as c on c.id = l.company_id
    left join auth_internal.people as p on p.id = l.owner_id
    where o.id = p_offer_id
$$;

reset role;
