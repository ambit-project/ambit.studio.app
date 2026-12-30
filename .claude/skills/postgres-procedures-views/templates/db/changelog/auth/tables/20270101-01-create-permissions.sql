--liquibase formatted sql

--changeset studio:20270101-01-create-permissions splitStatements:false stripComments:false
--comment: What each person may do. The smallest version: a real system has accounts and roles here.
set local role app_owner;

create table auth.user_permissions (
    user_id    uuid        not null,
    permission varchar(50) not null,
    primary key (user_id, permission)
);

reset role;

--rollback drop table auth.user_permissions;
