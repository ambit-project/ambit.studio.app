--liquibase formatted sql

--changeset studio:function-marketing-clean-file-name runOnChange:true splitStatements:false stripComments:false
--comment: The name that a person gave, safe to save on a disk of another person. It ends with what the file really is, so a picture that
--comment: calls itself page.html is never opened as a page.
set local role app_owner;

create or replace function marketing.clean_file_name(p_name text, p_content_type text) returns text
    language plpgsql
    immutable
    set search_path = pg_catalog, pg_temp
as $$
declare
    -- Without folders. Then without signs that are not seen, also those that turn the direction of writing and hide an ending.
    v_name text := regexp_replace(
        regexp_replace(coalesce(p_name, ''), '^.*[/\\]', ''),
        '[[:cntrl:]\u200b-\u200f\u2028-\u202e\u2060-\u2069\ufeff]', '', 'g'
    );
    v_ending text := case p_content_type when 'image/png' then 'png' when 'image/jpeg' then 'jpg' else 'pdf' end;
begin
    v_name := btrim(v_name, ' .');
    if v_name = '' then
        v_name := 'file';
    end if;
    if v_name !~* (case v_ending when 'jpg' then '\.jpe?g$' else '\.' || v_ending || '$' end) then
        v_name := v_name || '.' || v_ending;
    end if;
    if length(v_name) > 200 then
        raise exception 'The name of the file is too long.' using errcode = 'U1002', column = 'name';
    end if;
    return v_name;
end
$$;

reset role;
