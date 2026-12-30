-- TownOfHost-KR の部屋募集用。表には直接さわれない。読み書きは下の関数だけで行う。
-- 募集は 2 時間で自動的に消える。取り消せるのは出した本人(ブラウザに残る鍵を持つ人)だけ。

create table if not exists public.toh_listings (
  code text primary key,
  owner_hash text not null,
  ip_hash text not null default '',
  region text not null,
  mode text not null,
  host text not null,
  comment text not null default '',
  created_at timestamptz not null default now(),
  expires_at timestamptz not null
);
alter table public.toh_listings enable row level security;
revoke all on public.toh_listings from anon, authenticated;

create or replace function public.toh_room_post(p_token text, p_code text, p_region text, p_mode text, p_host text, p_comment text)
returns void language plpgsql security definer set search_path = public as $$
declare
  owner text := encode(sha256(convert_to(coalesce(p_token, ''), 'UTF8')), 'hex');
  headers json := nullif(current_setting('request.headers', true), '')::json;
  ip text := encode(sha256(convert_to('toh-kr:' || coalesce(split_part(headers->>'x-forwarded-for', ',', 1), ''), 'UTF8')), 'hex');
  room text := upper(trim(coalesce(p_code, '')));
  nm text := trim(coalesce(p_host, ''));
  note text := trim(coalesce(p_comment, ''));
begin
  if length(coalesce(p_token, '')) < 32 then raise exception '送信できませんでした'; end if;
  if room !~ '^([A-Z]{4}|[A-Z]{6})$' then raise exception '部屋コードは英字 4 文字か 6 文字です'; end if;
  if p_region is null or p_region not in ('asia', 'na', 'eu') then raise exception 'サーバーを選んでください'; end if;
  if p_mode is null or p_mode not in ('code', 'mod') then raise exception '部屋の種類を選んでください'; end if;
  if length(nm) < 1 or length(nm) > 20 then raise exception '名前は 1〜20 文字です'; end if;
  if length(note) > 100 then raise exception 'ひとことは 100 文字までです'; end if;
  if (nm || note) ~* '(https?:|www\.|discord\.gg|\.com/)' then raise exception 'URL は書けません'; end if;

  delete from toh_listings where expires_at < now();
  if exists (select 1 from toh_listings where code = room and owner_hash <> owner) then
    raise exception 'このコードは、ほかの人が募集中です';
  end if;
  if (select count(*) from toh_listings where ip_hash = ip and code <> room) >= 2 then raise exception '同時に出せる募集は 2 件までです'; end if;
  if (select count(*) from toh_listings where code <> room) >= 100 then raise exception '募集が混み合っています'; end if;

  insert into toh_listings(code, owner_hash, ip_hash, region, mode, host, comment, expires_at)
  values (room, owner, ip, p_region, p_mode, nm, note, now() + interval '2 hours')
  on conflict (code) do update set region = excluded.region, mode = excluded.mode, host = excluded.host,
    comment = excluded.comment, expires_at = excluded.expires_at;
end $$;

create or replace function public.toh_room_close(p_token text, p_code text)
returns void language sql security definer set search_path = public as $$
  delete from toh_listings
  where code = upper(p_code) and owner_hash = encode(sha256(convert_to(coalesce(p_token, ''), 'UTF8')), 'hex')
$$;

create or replace function public.toh_room_list()
returns table (code text, region text, mode text, host text, comment text, created_at timestamptz, expires_at timestamptz)
language sql stable security definer set search_path = public as $$
  select code, region, mode, host, comment, created_at, expires_at
  from toh_listings where expires_at > now() order by created_at desc limit 100
$$;

revoke all on function public.toh_room_post(text, text, text, text, text, text), public.toh_room_close(text, text), public.toh_room_list() from public;
grant execute on function public.toh_room_post(text, text, text, text, text, text), public.toh_room_close(text, text), public.toh_room_list() to anon, authenticated;

-- 遊び方(MOD の名前やバニラ)を選べるようにする追加分
alter table public.toh_listings add column if not exists game text not null default 'TownOfHost-KR';

create or replace function public.toh_room_post_v2(p_token text, p_code text, p_region text, p_mode text, p_game text, p_host text, p_comment text)
returns void language plpgsql security definer set search_path = public as $$
declare
  kind text := trim(coalesce(p_game, ''));
begin
  if length(kind) < 1 or length(kind) > 30 then raise exception '遊び方(MOD の名前)は 1〜30 文字です'; end if;
  if kind ~* '(https?:|www\.|discord\.gg|\.com/)' then raise exception 'URL は書けません'; end if;
  perform toh_room_post(p_token, p_code, p_region, p_mode, p_host, p_comment);
  update toh_listings set game = kind where code = upper(trim(p_code));
end $$;

create or replace function public.toh_room_list_v2()
returns table (code text, region text, mode text, game text, host text, comment text, created_at timestamptz, expires_at timestamptz)
language sql stable security definer set search_path = public as $$
  select code, region, mode, game, host, comment, created_at, expires_at
  from toh_listings where expires_at > now() order by created_at desc limit 100
$$;

revoke all on function public.toh_room_post_v2(text, text, text, text, text, text, text), public.toh_room_list_v2() from public;
grant execute on function public.toh_room_post_v2(text, text, text, text, text, text, text), public.toh_room_list_v2() to anon, authenticated;
