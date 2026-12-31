--liquibase formatted sql

--changeset studio:function-crm-app-companies-like-prospect runOnChange:true splitStatements:false stripComments:false
--comment: Companies that may be the same one: with the name inside theirs, or with the same website. Only a hint for sales.
--comment: In crm_app, because pre-sales does not see companies.
set local role app_owner;

create or replace function crm_app.companies_like_prospect(p_prospect_id uuid)
    returns table (id uuid, name text, tax_id text, website text)
    language plpgsql
    stable
    security definer
    set plan_cache_mode = force_custom_plan
    set search_path = pg_catalog, pg_temp
as $$
declare
    v_prospect crm.prospects;
    v_name text;
    v_host text;
begin
    select p.* into v_prospect from crm.prospects as p where p.id = p_prospect_id;
    -- Without the legal form, which half of the companies have in common.
    v_name := btrim(regexp_replace(v_prospect.name, '[\s,]+(sp\.?\s*z\s*o\.?\s*o\.?|s\.?\s*a\.?|sp\.?\s*[jk]\.?|gmbh|ltd\.?|inc\.?)\s*$', '', 'i'));
    v_name := '%' || regexp_replace(v_name, '([\\%_])', '\\\1', 'g') || '%';
    v_host := substring(v_prospect.website from '^https?://(?:www\.)?([^/?#:]+)');
    return query
    select c.id, c.name::text, c.tax_id::text, c.website::text
    from crm.companies as c
    where c.name ilike v_name
       or c.tax_id = v_prospect.tax_id
       or substring(c.website from '^https?://(?:www\.)?([^/?#:]+)') = v_host
    order by c.name, c.id
    limit 5;
end
$$;
comment on function crm_app.companies_like_prospect is 'At most 5 companies that may be the same as a prospect: with a name that
    contains its name, the same tax number or the same website. It is only a hint, to check before a new company is made from the
    prospect.';

reset role;
