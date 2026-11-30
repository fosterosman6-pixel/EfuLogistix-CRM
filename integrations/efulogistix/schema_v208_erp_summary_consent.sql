-- v208: the back office's "messages opted in" count uses each person's latest consent only.
-- A person whose number changed has an old row and a new one; only the newest counts, so someone
-- who later said no is not counted as opted in. Same signature and grants as v206.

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
