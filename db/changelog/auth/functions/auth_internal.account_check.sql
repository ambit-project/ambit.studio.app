--liquibase formatted sql

--changeset studio:function-auth-internal-account-check runOnChange:true splitStatements:false stripComments:false
--comment: The rules of one account, the same when it is created and changed.
set local role auth_owner;

create or replace function auth_internal.account_check(p_id uuid, p_login text, p_name text, p_roles text[]) returns void
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if coalesce(btrim(p_login), '') = '' then
        raise exception 'Enter a login.' using errcode = 'U1010', column = 'login';
    end if;
    -- Only what looks the same to everybody. An invisible character would make a login that nobody can type.
    if btrim(p_login) !~ '^[A-Za-z0-9._@+-]{1,100}$' then
        raise exception 'A login has at most 100 characters: letters without accents, digits and . _ - @ +' using errcode = 'U1011', column = 'login';
    end if;
    if coalesce(btrim(p_name), '') = '' then
        raise exception 'Enter a name.' using errcode = 'U1012', column = 'name';
    end if;
    if length(btrim(p_name)) > 200 then
        raise exception 'A name has at most 200 characters.' using errcode = 'U1013', column = 'name';
    end if;
    if coalesce(cardinality(p_roles), 0) = 0 then
        raise exception 'Choose at least one role.' using errcode = 'U1014', column = 'roles';
    end if;
    if exists (select 1 from auth.users as u where lower(u.login) = lower(btrim(p_login)) and u.id is distinct from p_id) then
        raise exception 'This login is already taken.' using errcode = 'U1902', column = 'login';
    end if;
end
$$;

reset role;
