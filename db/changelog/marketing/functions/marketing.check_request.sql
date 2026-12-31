--liquibase formatted sql

--changeset studio:function-marketing-check-request runOnChange:true splitStatements:false stripComments:false
--comment: The kind, the channel and the day. A day that has passed may stay, but nobody can choose one.
set local role app_owner;

create or replace function marketing.check_request(
    p_kind text, p_channel text, p_due_on date, p_previous_due_on date default null) returns void
    language plpgsql
    stable
    set search_path = pg_catalog, pg_temp
as $$
begin
    if p_kind is null or p_kind not in ('campaign', 'social_post') then
        raise exception 'Choose a campaign or a post.' using errcode = 'U1091', column = 'kind';
    end if;
    if p_kind = 'campaign' and p_channel is not null then
        raise exception 'Only a post has a channel.' using errcode = 'U1092', column = 'channel';
    end if;
    if p_kind = 'social_post' and (p_channel is null or p_channel not in ('linkedin', 'facebook', 'instagram', 'other')) then
        raise exception 'Choose where the post goes.' using errcode = 'U1092', column = 'channel';
    end if;
    if p_due_on is null then
        raise exception 'Choose the day when it has to be ready.' using errcode = 'U1001', column = 'due_on';
    end if;
    if p_due_on < marketing.today() and p_due_on is distinct from p_previous_due_on then
        raise exception 'This day has already passed.' using errcode = 'U1093', column = 'due_on';
    end if;
end
$$;

reset role;
