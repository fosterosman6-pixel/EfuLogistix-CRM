-- v206: read-only numbers for the EfuLogistix and Technologies back office (ERP, separate Azure app).
-- The back office calls these through the REST API every hour with the anon key plus its own secret key.
--
-- Safety:
--  * Both functions only read and return totals or a short per-person summary.
--  * They need a secret key. Only its SHA-256 hash is stored, in a table nobody can read through the API.
--  * Set the key once (pick a long random value; the same value goes in Azure as Apps__EfuLogistix__ErpKey):
--      insert into public.erp_access (id, key_hash)
--      values (1, encode(extensions.digest('PUT-THE-KEY-HERE', 'sha256'), 'hex'))
--      on conflict (id) do update set key_hash = excluded.key_hash;

create table if not exists public.erp_access (
  id int primary key default 1 check (id = 1),
  key_hash text not null
);
alter table public.erp_access enable row level security;          -- no policies: unreadable through the API
revoke all on public.erp_access from anon, authenticated;

create or replace function public._erp_key_ok(p_key text) returns boolean
language sql stable security definer set search_path = public, extensions as $$
  select exists (
    select 1 from public.erp_access
    where key_hash = encode(extensions.digest(coalesce(p_key, ''), 'sha256'), 'hex')
  );
$$;
revoke all on function public._erp_key_ok(text) from public, anon, authenticated;

-- Totals for one Malawi day.
create or replace function public.erp_summary(p_key text, p_day date)
returns json
language plpgsql stable security definer set search_path = public as $$
declare
  d0 timestamptz := (p_day::timestamp at time zone 'Africa/Blantyre');
  d1 timestamptz := d0 + interval '1 day';
begin
  if not public._erp_key_ok(p_key) then
    raise exception 'not allowed' using errcode = '42501';
  end if;
  return json_build_object(
    'day', p_day,
    'stats', json_build_object(
      'trips_completed', (select count(*) from trips where status = 'completed' and ended_at >= d0 and ended_at < d1),
      'trip_money',      (select coalesce(sum(total), 0) from trips where status = 'completed' and ended_at >= d0 and ended_at < d1),
      'seat_bookings',   (select count(*) from bookings where kind = 'seat' and created_at >= d0 and created_at < d1),
      'commission',      (select coalesce(-sum(amount), 0) from owner_balance_entries
                            where kind = 'fee' and status = 'confirmed' and created_at >= d0 and created_at < d1),
      'drivers_on_duty', (select count(*) from shifts where status = 'on_duty' and ended_at is null),
      'failed_trips',    (select count(*) from incidents where status = 'open'),
      'papers_to_check', (select (select count(*) from documents where status = 'pending')
                               + (select count(*) from trucks where status = 'pending')),
      'low_balance_owners', (select count(*) from profiles where role = 'owner' and public._owner_balance(id) < 0),
      'app_errors',      (select count(*) from app_errors where created_at >= d0 and created_at < d1),
      'new_users',       (select count(*) from profiles where created_at >= d0 and created_at < d1),
      'messages_opted_in', (select count(*) from (
                             select distinct on (coalesce(mc.profile_id::text, mc.phone)) mc.status
                               from marketing_consents mc
                              order by coalesce(mc.profile_id::text, mc.phone), mc.updated_at desc) latest
                            where latest.status = 'in')
    )
  );
end $$;
revoke all on function public.erp_summary(text, date) from public, authenticated;
grant execute on function public.erp_summary(text, date) to anon;

-- People who joined or travelled since a time: phone, name, role, dates, trips or bookings, SMS opt-in.
create or replace function public.erp_people(p_key text, p_since timestamptz)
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
  )
  select pr.phone, pr.full_name, pr.role, pr.created_at, per.last_at, coalesce(per.n, 0),
         coalesce((select mc.status = 'in' from marketing_consents mc where mc.profile_id = pr.id limit 1), false)
    from profiles pr
    left join per on per.pid = pr.id
   where coalesce(pr.phone, '') <> ''
     and (pr.created_at >= p_since or per.last_at >= p_since)
   limit 20000;
end $$;
revoke all on function public.erp_people(text, timestamptz) from public, authenticated;
grant execute on function public.erp_people(text, timestamptz) to anon;
