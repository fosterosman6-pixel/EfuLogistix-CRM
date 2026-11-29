-- v207: the back office reads people in pages, and also sees message-consent changes.
-- erp_people(p_key, p_since, p_after, p_limit): people who joined, were active, or changed their
-- message consent since p_since; sorted by phone, starting after p_after, at most p_limit (1..5000) rows.
-- Replaces the v206 two-argument version. Read-only; callable by anon only with the secret key.

drop function if exists public.erp_people(text, timestamptz);

create or replace function public.erp_people(p_key text, p_since timestamptz, p_after text default null, p_limit int default 1000)
returns table (phone text, name text, role text, joined_at timestamptz, last_active_at timestamptz, count int, messages_consent boolean)
language plpgsql stable security definer set search_path = public as $$
begin
  if not public._erp_key_ok(p_key) then
    raise exception 'not allowed' using errcode = '42501';
  end if;
  return query
  with active as (
    select b.passenger_id as pid, max(b.created_at) as last_at, count(*) as n
      from bookings b where b.passenger_id is not null group by b.passenger_id
    union all
    select t.driver_id, max(t.started_at), count(*) from trips t group by t.driver_id
  ), per as (
    select a.pid, max(a.last_at) as last_at, sum(a.n)::int as n from active a group by a.pid
  ), consent as (
    select distinct on (mc.profile_id) mc.profile_id, mc.status, mc.updated_at
      from marketing_consents mc where mc.profile_id is not null
     order by mc.profile_id, mc.updated_at desc
  )
  select pr.phone, pr.full_name, pr.role, pr.created_at, per.last_at, coalesce(per.n, 0),
         coalesce(c.status = 'in', false)
    from profiles pr
    left join per on per.pid = pr.id
    left join consent c on c.profile_id = pr.id
   where coalesce(pr.phone, '') <> ''
     and (pr.created_at >= p_since or per.last_at >= p_since or c.updated_at >= p_since)
     and (p_after is null or pr.phone > p_after)
   order by pr.phone
   limit greatest(1, least(coalesce(p_limit, 1000), 5000));
end $$;
revoke all on function public.erp_people(text, timestamptz, text, int) from public, authenticated;
grant execute on function public.erp_people(text, timestamptz, text, int) to anon;
