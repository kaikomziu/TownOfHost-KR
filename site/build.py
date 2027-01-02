# 公式サイトのトップ(index.html)、役職 wiki(wiki.html)、お知らせ(news.html)を MOD のソースから作る。使い方: python site/build.py
import csv, glob, html, json, os, re

root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
def read(p): return open(os.path.join(root, p), encoding='utf-8-sig').read()

text = {r[0]: r for r in csv.reader(read('Resources/string.csv').splitlines()) if r}
def ja(key):
    r = text.get(key)
    if not r: return ''
    s = r[2] if len(r) > 2 and r[2] else r[1]
    return re.sub(r'</?(color|size|b|i)[^>]*>', '', s).replace('\\n', '\n')

# README の表から、追加役職の初期値と出典を拾う
extra = {}
for line in read('README.md').splitlines():
    c = [x.strip() for x in line.strip('|').split('|')]
    if line.startswith('|') and len(c) == 4 and c[0] not in ('役職', '') and not c[0].startswith('-'):
        extra[c[0].removesuffix('(試作)')] = (c[2], c[3])

# 本家にもある役職の、元の MOD(追加役職には数えない)
origins = {}
section = read('README.md').partition('## 本家にもある役職の出典')[2].partition('\n## ')[0]
for line in section.splitlines():
    c = [x.strip() for x in line.strip('|').split('|')]
    if line.startswith('|') and len(c) == 3 and c[0] != '役職' and not c[0].startswith('-'):
        origins[c[0]] = c[1]

defaults = {'Impostor': '#ff1919', 'Madmate': '#ff1919', 'Crewmate': '#8cffff', 'Neutral': '#ffffff'}
roles = []
for path in sorted(glob.glob(os.path.join(root, 'Roles', '**', '*.cs'), recursive=True)):
    s = open(path, encoding='utf-8-sig').read()
    for m in re.finditer(r'SimpleRoleInfo\.Create\(([\s\S]*?)\);', s):
        a = m.group(1)
        name = re.search(r'CustomRoles\.(\w+)', a).group(1)
        team = re.search(r'CustomRoleTypes\.(\w+)', a).group(1)
        col = re.search(r'"(#[0-9a-fA-F]{6})"', a)
        roles.append((name, team, col.group(1) if col else defaults[team]))

roles += [('Lovers', 'Addon', '#ff6be4'), ('LastImpostor', 'Addon', '#ff1919'),
          ('Watcher', 'Addon', '#800080'), ('Workhorse', 'Addon', '#00ffff'),
          ('ModifierHauntedWolf', 'Addon', '#b35900'), ('ModifierSpelunker', 'Addon', '#b8860b'), ('ModifierGuesser', 'Addon', '#f5e663'),
          ('Cantera', 'Addon', '#ffd966'), ('GhostMechanic', 'Addon', '#8ecae6'), ('Mirage', 'Addon', '#c27ba0'), ('Revenant', 'Addon', '#cc0000'),
          ('HASFox', 'HideAndSeek', '#e478ff'), ('HASTroll', 'HideAndSeek', '#00ff00')]

data = []
for name, team, color in roles:
    title = ja(name)
    info = ja(name + 'InfoLong')
    assert title and info, name
    # 説明の先頭の「(陣営):」はページ側の分類と重なるので落とす
    info = re.sub(r'^[((][^\n]*[))][::]?\s*\n', '', info)
    values, source = extra.get(title, ('', ''))
    data.append(dict(id=name, name=title, team=team, color=color, short=ja(name + 'Info'),
                     info=info, values=values, source=source, origin=origins.pop(title, '')))

assert not origins, f'wiki に無い役職名: {list(origins)}'

version = re.search(r'PluginVersion = "([^"]+)"', read('main.cs')).group(1)
page = read('site/template.html').replace('__VERSION__', html.escape(version)) \
    .replace('__DATA__', json.dumps(data, ensure_ascii=False).replace('<', '\\u003c'))
def write(name, s): open(os.path.join(root, 'site', name), 'w', encoding='utf-8', newline='\n').write(s)
write('wiki.html', page)
added = [d for d in data if d['source']]
# トップに流す役職名(2 列。1 列分を 2 回並べて、切れ目なく流す)
def marquee(rows, cls):
    chips = ''.join(f'<span style="color:color-mix(in srgb, {d["color"]} 60%, white)">{html.escape(d["name"])}</span>' for d in rows)
    return f'<div class="{cls}">{chips * 2}</div>'
pick = added[::max(1, len(added) // 48)]
home = read('site/home.html').replace('__VERSION__', html.escape(version)).replace('__COUNT__', str(len(data))) \
    .replace('__ADDED__', str(len(added))).replace('__ROLES__', marquee(pick[::2], '') + marquee(pick[1::2], 'rev'))
write('index.html', home)

# お知らせ: 変更履歴の見出しと箇条書きから作る(未公開の版は載せない)
def inline(t): return re.sub(r'`([^`]+)`', r'<code>\1</code>', html.escape(t, quote=False))
entries = []
for block in re.split(r'^## ', read('CHANGELOG.md'), flags=re.M)[1:]:
    head, _, body = block.partition('\n')
    if '未公開' in head: continue
    when, _, title = head.partition(' — ')
    items = ''.join(f'<li>{inline(l.strip()[2:])}</li>' for l in body.splitlines() if l.strip().startswith('- '))
    entries.append(f'<article class="card entry"><time>{html.escape(when.replace(" JST", ""))}</time><h2>{inline(title)}</h2><ul>{items}</ul></article>')
write('news.html', read('site/news_template.html').replace('__NEWS__', '\n'.join(entries)))
print(len(data), '役職', {t: sum(d['team'] == t for d in data) for t in dict.fromkeys(d['team'] for d in data)},
      '追加役職', sum(bool(d['source']) for d in data))
