-- TownOfHost-KR の実績サイト用。SHR+ の実績サイトと同じ形で、表は別にする。
-- 表には直接さわれない。読み書きは下の関数だけで行う。

create table if not exists public.toh_rooms (
  secret_hash text primary key,
  name text not null default '',
  created_at timestamptz not null default now()
);

create table if not exists public.toh_records (
  secret_hash text not null references public.toh_rooms(secret_hash) on delete cascade,
  code text not null,
  name text not null default '',
  games int not null default 0, wins int not null default 0, imp_wins int not null default 0,
  crew_survive_wins int not null default 0, neutral_wins int not null default 0,
  streak int not null default 0, best_streak int not null default 0, kills int not null default 0,
  survived int not null default 0, exiled int not null default 0, crew_wins int not null default 0,
  losses int not null default 0, lose_streak int not null default 0, best_lose_streak int not null default 0,
  tasks int not null default 0,
  updated_at timestamptz not null default now(),
  primary key (secret_hash, code)
);
create index if not exists toh_records_code_idx on public.toh_records (code);

alter table public.toh_rooms enable row level security;
alter table public.toh_records enable row level security;
revoke all on public.toh_rooms, public.toh_records from anon, authenticated;

create or replace function public.toh_register(p_secret text, p_name text)
returns void language plpgsql security definer set search_path = public as $$
begin
  if p_secret is null or length(p_secret) < 32 then raise exception 'bad secret'; end if;
  if (select count(*) from toh_rooms) >= 5000 then raise exception 'too many rooms'; end if;
  insert into toh_rooms(secret_hash, name)
  values (encode(sha256(convert_to(p_secret, 'UTF8')), 'hex'), left(coalesce(p_name, ''), 30))
  on conflict (secret_hash) do nothing;
end $$;

create or replace function public.toh_upsert(p_secret text, p_records jsonb)
returns void language plpgsql security definer set search_path = public as $$
declare
  h text := encode(sha256(convert_to(coalesce(p_secret, ''), 'UTF8')), 'hex');
begin
  if not exists (select 1 from toh_rooms where secret_hash = h) then raise exception 'unknown room'; end if;
  if jsonb_typeof(p_records) <> 'array' or jsonb_array_length(p_records) > 100 then raise exception 'bad records'; end if;
  insert into toh_records as t (secret_hash, code, name, games, wins, imp_wins, crew_survive_wins, neutral_wins,
    streak, best_streak, kills, survived, exiled, crew_wins, losses, lose_streak, best_lose_streak, tasks, updated_at)
  select h, r.code, left(coalesce(r.name, ''), 30),
    least(greatest(coalesce(r.games, 0), 0), 100000), least(greatest(coalesce(r.wins, 0), 0), 100000),
    least(greatest(coalesce(r.imp_wins, 0), 0), 100000), least(greatest(coalesce(r.crew_survive_wins, 0), 0), 100000),
    least(greatest(coalesce(r.neutral_wins, 0), 0), 100000), least(greatest(coalesce(r.streak, 0), 0), 100000),
    least(greatest(coalesce(r.best_streak, 0), 0), 100000), least(greatest(coalesce(r.kills, 0), 0), 1000000),
    least(greatest(coalesce(r.survived, 0), 0), 100000), least(greatest(coalesce(r.exiled, 0), 0), 100000),
    least(greatest(coalesce(r.crew_wins, 0), 0), 100000), least(greatest(coalesce(r.losses, 0), 0), 100000),
    least(greatest(coalesce(r.lose_streak, 0), 0), 100000), least(greatest(coalesce(r.best_lose_streak, 0), 0), 100000),
    least(greatest(coalesce(r.tasks, 0), 0), 10000000), now()
  from jsonb_to_recordset(p_records) as r(code text, name text, games int, wins int, imp_wins int, crew_survive_wins int,
    neutral_wins int, streak int, best_streak int, kills int, survived int, exiled int, crew_wins int, losses int,
    lose_streak int, best_lose_streak int, tasks int)
  where r.code is not null and length(r.code) between 3 and 40 and position('#' in r.code) > 0
  on conflict (secret_hash, code) do update set
    name = case when excluded.name = '' then t.name else excluded.name end,
    games = excluded.games, wins = excluded.wins, imp_wins = excluded.imp_wins,
    crew_survive_wins = excluded.crew_survive_wins, neutral_wins = excluded.neutral_wins,
    streak = excluded.streak, best_streak = excluded.best_streak, kills = excluded.kills,
    survived = excluded.survived, exiled = excluded.exiled, crew_wins = excluded.crew_wins,
    losses = excluded.losses, lose_streak = excluded.lose_streak,
    best_lose_streak = excluded.best_lose_streak, tasks = excluded.tasks, updated_at = now();
end $$;

-- 1 人分を、全部の部屋の合計で返す(フレンドコードを知っている人だけが引ける)
create or replace function public.toh_get(p_code text)
returns table (name text, rooms int, updated_at timestamptz, games int, wins int, imp_wins int, crew_survive_wins int,
  neutral_wins int, streak int, best_streak int, kills int, survived int, exiled int, crew_wins int, losses int,
  lose_streak int, best_lose_streak int, tasks int)
language sql stable security definer set search_path = public as $$
  select (array_agg(r.name order by r.updated_at desc))[1], count(*)::int, max(r.updated_at),
    sum(r.games)::int, sum(r.wins)::int, sum(r.imp_wins)::int, sum(r.crew_survive_wins)::int, sum(r.neutral_wins)::int,
    (array_agg(r.streak order by r.updated_at desc))[1], max(r.best_streak), sum(r.kills)::int, sum(r.survived)::int,
    sum(r.exiled)::int, sum(r.crew_wins)::int, sum(r.losses)::int,
    (array_agg(r.lose_streak order by r.updated_at desc))[1], max(r.best_lose_streak), sum(r.tasks)::int
  from toh_records r where r.code = p_code
  having count(*) > 0
$$;

-- ランキングは名前だけを返す(フレンドコードは出さない)
create or replace function public.toh_ranking(p_kind text)
returns table (rank int, name text, value int, games int)
language sql stable security definer set search_path = public as $$
  with total as (
    select (array_agg(r.name order by r.updated_at desc))[1] as name,
      sum(r.wins)::int as wins, max(r.best_streak) as streak, sum(r.imp_wins)::int as imp,
      sum(r.kills)::int as kills, sum(r.games)::int as games
    from toh_records r group by r.code
  ), picked as (
    select total.name, total.games,
      case p_kind when 'streak' then total.streak when 'imp' then total.imp when 'kills' then total.kills
        when 'games' then total.games else total.wins end as value
    from total
  )
  select (row_number() over (order by p.value desc, p.games))::int, p.name, p.value, p.games
  from picked p where p.value > 0 order by p.value desc, p.games limit 10
$$;

revoke all on function public.toh_register(text, text), public.toh_upsert(text, jsonb), public.toh_get(text), public.toh_ranking(text) from public;
grant execute on function public.toh_register(text, text), public.toh_upsert(text, jsonb), public.toh_get(text), public.toh_ranking(text) to anon, authenticated;
