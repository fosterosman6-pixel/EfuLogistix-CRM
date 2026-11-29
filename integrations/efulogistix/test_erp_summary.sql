-- Test for erp_summary.sql. Run on a scratch database after the EfuLogistix schema and erp_summary.sql.
-- Inserts sample rows, so never run it on the live database.
insert into erp_access values (1, encode(extensions.digest('test-key','sha256'),'hex'));
insert into profiles (id, full_name, phone, role) values ('00000000-0000-0000-0000-000000000001','Chikondi','0991234567','owner'),('00000000-0000-0000-0000-000000000002','Driver K','0881112222','driver');
insert into trips (driver_id, status, ended_at, total) values ('00000000-0000-0000-0000-000000000002','completed', now(), 3000),('00000000-0000-0000-0000-000000000002','failed', now(), 0);
insert into bookings (passenger_id, kind) values ('00000000-0000-0000-0000-000000000001','seat');
insert into owner_balance_entries (kind, amount, status) values ('fee', -150, 'confirmed');
insert into shifts (status) values ('on_duty');
insert into marketing_consents (phone, profile_id, status) values ('0991234567','00000000-0000-0000-0000-000000000001','in');
\echo == summary with key
select erp_summary('test-key', (now() at time zone 'Africa/Blantyre')::date);
\echo == people
select * from erp_people('test-key', now() - interval '1 day');
\echo == wrong key must fail
do $$ begin perform erp_summary('wrong', current_date); raise exception 'SHOULD HAVE FAILED'; exception when insufficient_privilege then raise notice 'refused as expected'; end $$;
\echo == anon cannot read the key table
set role anon; do $$ begin perform 1 from erp_access; raise exception 'SHOULD HAVE FAILED'; exception when insufficient_privilege then raise notice 'key table hidden as expected'; end $$; reset role;
