--liquibase formatted sql

--changeset studio:view-auth-internal-people runOnChange:true splitStatements:false stripComments:false
--comment: Names for the other schemas. Nothing else about an account leaves auth.
set local role auth_owner;

create or replace view auth_internal.people as
select u.id, u.name, u.is_active
from auth.users as u;

grant select on auth_internal.people to crm_owner, delivery_owner, billing_owner;

reset role;
