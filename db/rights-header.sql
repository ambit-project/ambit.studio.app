--liquibase formatted sql

--changeset studio:rights runAlways:true runOnChange:true splitStatements:false stripComments:false
--comment: All rights to the objects of the database. The Dockerfile makes this file from rights-header.sql and from every "grant" and
--comment: "alter default privileges" in the changelog. It runs at the end of each migration, because Portabase restores a backup without
--comment: rights: the services could read nothing, and everybody could run everything.
do $$
declare
    v_schema text;
begin
    for v_schema in
        select n.nspname from pg_namespace as n
        where n.nspname !~ '^pg_' and n.nspname not in ('information_schema', 'public', 'extensions')
    loop
        execute format('revoke all on schema %I from public, app', v_schema);
        execute format('revoke all on all tables in schema %I from public, app', v_schema);
        execute format('revoke all on all sequences in schema %I from public, app', v_schema);
        execute format('revoke all on all routines in schema %I from public, app', v_schema);
        -- A public schema is open as a whole. Its "tables" are only views. Default privileges do it for new objects, not for these.
        if v_schema like '%\_app' then
            execute format('grant select on all tables in schema %I to app', v_schema);
            execute format('grant execute on all routines in schema %I to app', v_schema);
        end if;
    end loop;
end
$$;

-- From the files of the changelog:
