"""Fetch the Yu-Gi-Oh Abridged Series season listings and transcripts from the ygotas wiki.

Source: https://ygotas.fandom.com (community content under CC-BY-SA).
The raw wikitext is cached under Docs/EpisodeSources/abridged/ so the episode
builder can run offline and the source for every line stays auditable.
"""
from pathlib import Path
import urllib.request, urllib.parse, json, re, time

OUT = Path('Docs/EpisodeSources/abridged')
OUT.mkdir(parents=True, exist_ok=True)
API = 'https://ygotas.fandom.com/api.php'

def wikitext(page):
    url = API + '?action=parse&prop=wikitext&format=json&page=' + urllib.parse.quote(page)
    req = urllib.request.Request(url, headers={'User-Agent': 'DuelWorldDev/1.0 (local project)'})
    data = json.loads(urllib.request.urlopen(req, timeout=60).read())
    return data['parse']['wikitext']['*']

listing = {}
for season in range(1, 6):
    page = 'Season_%d_episode_listing' % season
    raw = wikitext(page)
    (OUT / ('listing_%d.wiki' % season)).write_text(raw, encoding='utf8')
    rows = []
    for block in raw.split('\n|-'):
        m = re.search(r"'''(\d{3})'''", block)
        title = re.search(r'\{\{Listed episode title\|([^}|]+)', block)
        if not (m and title): continue
        original = re.findall(r'Yu-Gi-Oh! - Episode (\d+)', block)
        name = title.group(1).strip()
        rows.append({'number': int(m.group(1)), 'title': name,
                     'page': name + '/Transcript', 'original': [int(x) for x in original]})
    listing[season] = rows
    print('season', season, len(rows), 'episodes')

(OUT / 'listing.json').write_text(json.dumps(listing, indent=1), encoding='utf8')

for season, rows in listing.items():
    for row in rows:
        target = OUT / ('%03d_%s.wiki' % (row['number'], re.sub(r'[^A-Za-z0-9]+', '_', row['title']).strip('_')))
        if target.exists(): continue
        try:
            raw = wikitext(row['page'])
        except Exception as exc:
            print('FAILED', row['number'], row['page'], exc)
            continue
        target.write_text(raw, encoding='utf8')
        print('fetched', row['number'], row['title'])
        time.sleep(0.4)

print('done')
