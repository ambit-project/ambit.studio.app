--liquibase formatted sql

--changeset studio:owner-after-restore runAlways:true runOnChange:true splitStatements:false stripComments:false
--comment: Portabase restores a backup without owners, so everything belongs to app_migrator. Here it goes back to app_owner, before the
--comment: other files, which could not replace it. When nothing was restored, this finds nothing to do.
do $$
declare
    v_schema  record;
    v_command text;
begin
    for v_schema in
        select n.oid, n.nspname, n.nspowner from pg_namespace as n
        where n.nspname !~ '^pg_' and n.nspname not in ('information_schema', 'public', 'extensions')
    loop
        -- First the schema, because the new owner of an object has to be allowed to create in it.
        if v_schema.nspowner = 'app_migrator'::regrole then
            execute format('alter schema %I owner to app_owner', v_schema.nspname);
        end if;
        for v_command in
            select format('alter table %s owner to app_owner', c.oid::regclass) from pg_class as c
            where c.relnamespace = v_schema.oid and c.relowner = 'app_migrator'::regrole
              and (c.relkind in ('r', 'p', 'v', 'm')
                   -- The sequence of a column goes together with its table.
                   or c.relkind = 'S' and not exists (
                       select from pg_depend as d
                       where d.classid = 'pg_class'::regclass and d.objid = c.oid and d.deptype in ('a', 'i')))
            union all
            select format('alter routine %s owner to app_owner', p.oid::regprocedure) from pg_proc as p
            where p.pronamespace = v_schema.oid and p.proowner = 'app_migrator'::regrole
        loop
            execute v_command;
        end loop;
    end loop;

    -- Indexes use what is there, and the files that make them run before the rights are back.
    if to_regnamespace('extensions') is not null then
        grant usage on schema extensions to app_owner;
    end if;

    -- Portabase makes this schema again as its own. Then the next backup would contain it, and could not be restored.
    if exists (select from pg_namespace where nspname = 'public' and nspowner = 'app_migrator'::regrole) then
        alter schema public owner to pg_database_owner;
        comment on schema public is 'standard public schema';
    end if;
end
$$;
