--liquibase formatted sql

--changeset studio:view-auth-internal-people-permissions runOnChange:true splitStatements:false stripComments:false
--comment: Who may do what, e.g. to whom a lead can be given.
set local role app_owner;

create or replace view auth_internal.people_permissions as
select distinct ur.user_id, rp.permission
from auth.user_roles as ur
join auth.role_permissions as rp on rp.role = ur.role;

reset role;
