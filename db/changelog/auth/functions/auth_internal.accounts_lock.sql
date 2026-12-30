--liquibase formatted sql

--changeset studio:function-auth-internal-accounts-lock runOnChange:true splitStatements:false stripComments:false
--comment: The first line of every change of accounts. One at a time, and the permission is checked after waiting.
set local role auth_owner;

create or replace function auth_internal.accounts_lock() returns void
    language plpgsql
    set search_path = pg_catalog, pg_temp
as $$
begin
    -- Two administrators could block each other, or take the role from each other, at the same moment. They change different
    -- rows, so this lock lets in one change of accounts at a time. The second one then sees what the first one did.
    perform pg_advisory_xact_lock(hashtext('studio.administrators'));
    perform auth_internal.require_permission('accounts.manage');
end
$$;

reset role;
