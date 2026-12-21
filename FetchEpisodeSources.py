"""Fetch episode titles and short summaries from Wikipedia for the eight Duel World series.

Only factual titles/summaries are kept, with attribution. Full copyrighted episode
transcripts are NOT downloaded; the RPG scripts are written from these facts.
Source: Wikipedia, CC BY-SA 4.0. See Docs/EpisodeSources/ATTRIBUTION.txt.
"""
from pathlib import Path
import urllib.request, urllib.parse, json, re, time

OUT = Path('Docs/EpisodeSources')
OUT.mkdir(parents=True, exist_ok=True)

PAGES = {
    '1_duel_monsters': 'List of Yu-Gi-Oh! episodes',
    '2_gx': 'List of Yu-Gi-Oh! GX episodes',
    '3_5ds': "List of Yu-Gi-Oh! 5D's episodes",
    '4_zexal': 'List of Yu-Gi-Oh! ZEXAL episodes',
    '5_arcv': 'List of Yu-Gi-Oh! Arc-V episodes',
    '6_vrains': 'List of Yu-Gi-Oh! VRAINS episodes',
    '7_sevens': 'List of Yu-Gi-Oh! Sevens episodes',
    '8_go_rush': 'List of Yu-Gi-Oh! Go Rush!! episodes',
}

def wikitext(title):
    url = ('https://en.wikipedia.org/w/api.php?action=parse&prop=wikitext&format=json&page='
           + urllib.parse.quote(title))
    req = urllib.request.Request(url, headers={'User-Agent': 'DuelWorldDev/1.0 (local project)'})
    data = json.loads(urllib.request.urlopen(req, timeout=40).read())
    return data['parse']['wikitext']['*'], data['parse']['title']

def field(block, name):
    m = re.search(r'\|\s*' + name + r'\s*=\s*([^\n]*)', block)
    return m.group(1).strip() if m else ''

def clean(text):
    text = re.sub(r'\[\[[^\]|]+\|([^\]]+)\]\]', r'\1', text)
    text = re.sub(r'\[\[([^\]]+)\]\]', r'\1', text)
    text = re.sub(r"\{\{[^{}]*\}\}", '', text)
    text = re.sub(r'<[^>]+>', '', text)
    text = re.sub(r"'''?", '', text)
    text = re.sub(r'&nbsp;', ' ', text)
    return re.sub(r'\s+', ' ', text).strip()

summary = {}
for key, page in PAGES.items():
    try:
        raw, resolved = wikitext(page)
    except Exception as exc:
        print(key, 'FETCH FAILED', exc)
        continue
    blocks = re.split(r'\{\{Episode list(?:/sublist)?\b', raw)[1:]
    rows = []
    for block in blocks:
        number = clean(field(block, 'EpisodeNumber'))
        if not number:
            number = clean(field(block, 'EpisodeNumber2'))
        title = clean(field(block, 'Title'))
        synopsis = clean(field(block, 'ShortSummary'))
        if not number.isdigit() or not title:
            continue
        rows.append({'number': int(number), 'title': title, 'summary': synopsis})
    rows.sort(key=lambda r: r['number'])
    summary[key] = {'sourcePage': resolved, 'episodes': rows}
    print(key, len(rows), 'episodes from', resolved)
    time.sleep(0.3)

(OUT / 'episodes.json').write_text(json.dumps(summary, ensure_ascii=False, indent=1), encoding='utf8')
(OUT / 'ATTRIBUTION.txt').write_text(
    'Episode titles and short summaries fetched from Wikipedia (en.wikipedia.org).\n'
    'Wikipedia text is available under CC BY-SA 4.0; see\n'
    'https://en.wikipedia.org/wiki/Wikipedia:Text_of_the_Creative_Commons_Attribution-ShareAlike_4.0_International_License\n'
    'Only factual titles and short summaries are stored. Full episode transcripts are not\n'
    'downloaded or redistributed. All RPG dialogue in the game is newly written.\n', encoding='utf8')
print('wrote', OUT / 'episodes.json')
