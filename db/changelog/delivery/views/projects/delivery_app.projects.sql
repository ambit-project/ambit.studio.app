--liquibase formatted sql

--changeset studio:view-delivery-app-projects runOnChange:true splitStatements:false stripComments:false
--comment: All projects. ?q= looks into the code, the name and the client. is_open is a filter for lists.
set local role app_owner;

create or replace view delivery_app.projects as
select p.id, p.code, p.name, p.client_id, c.name as client_name, p.manager_id, m.name as manager_name, p.status,
       p.starts_on, p.ends_on, p.created_at,
       (
           select count(*) from delivery.project_services as s
           where s.project_id = p.id and s.status = 'active' and s.billing = 'one_time'
       ) as open_work_count,
       (
           select min(s.renews_on) from delivery.project_services as s where s.project_id = p.id and s.status = 'active'
       ) as next_renewal_on,
       p.xmin::text::bigint as row_version, p.status in ('planned', 'active', 'on_hold') as is_open
from delivery.projects as p
join delivery.clients as c on c.id = p.client_id
left join auth_internal.people as m on m.id = p.manager_id;
comment on column delivery_app.projects.code is '@search';
comment on column delivery_app.projects.name is '@search';
comment on column delivery_app.projects.client_name is '@search';
comment on column delivery_app.projects.open_work_count is 'Services paid for once that are not finished. Until then the project cannot be done.';
comment on view delivery_app.projects is '@tool Projects for clients. status is planned, active, on_hold, done or cancelled.
    nextRenewalOn is the nearest day when a service of the project has to be renewed.';

reset role;
