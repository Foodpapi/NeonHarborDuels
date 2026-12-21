"""Build machine-1 episode scripts from the Yu-Gi-Oh Abridged transcripts (LK standard).

Every line of dialogue keeps the transcript's wording and order; long lines are only
split so they fit the in-game dialogue box. Stage directions become narration, location
headings choose the map, and the duel catalog (Matches.txt) supplies the playable duels
and memory duels at the point where the episode mentions them.

Source: ygotas.fandom.com, CC-BY-SA (see Docs/EpisodeSources/abridged/).
Episodes 1 and 2 are authored by hand and are never overwritten.
"""
from pathlib import Path
import json, re, html

WIKI = Path('Docs/EpisodeSources/abridged')
MIRROR = Path('Assets/Resources/Series/Scripts')
SOURCE = Path('RPGMaker/DuelWorld/data/EpisodeScripts')
MAX_LINE = 180
PROTECTED = {1, 2, 41, 42}

canonical = {
    'YUGI': 'Yugi Muto', 'YAMI': 'Yami Yugi', 'JOEY': 'Joey Wheeler', 'JONOUCHI': 'Joey Wheeler',
    'TRISTAN': 'Tristan Taylor', 'HONDA': 'Tristan Taylor', 'TEA': 'Tea Gardner', 'TA': 'Tea Gardner',
    'KAIBA': 'Seto Kaiba', 'MOKUBA': 'Mokuba Kaiba', 'GRANDPA': 'Solomon Moto', 'SOLOMON': 'Solomon Moto',
    'PEGASUS': 'Maximillion Pegasus', 'MAI': 'Mai Valentine', 'REX': 'Rex Raptor', 'WEEVIL': 'Weevil Underwood',
    'BAKURA': 'Yami Bakura', 'SERENITY': 'Serenity Wheeler', 'DUKE': 'Duke Devlin', 'MARIK': 'Marik Ishtar',
    'ODION': 'Odion', 'ISHIZU': 'Ishizu Ishtar', 'KEMO': 'Kemo', 'SHADI': 'Shadi', 'BECKY': 'Rebecca Hawkins',
    'REBECCA': 'Rebecca Hawkins', 'VALON': 'Valon', 'RAFAEL': 'Rafael', 'ALISTER': 'Alister',
    'DARTZ': 'Dartz', 'NOAH': 'Noah Kaiba', 'GOZABURO': 'Gozaburo Kaiba', 'LEON': 'Leon von Schroeder',
    'ZIGFRIED': 'Zigfried von Schroeder', 'VIVIAN': 'Vivian Wong', 'PANIK': 'Panik', 'ARKANA': 'Arkana',
    'ESPA': 'Espa Roba', 'BONZ': 'Bonz', 'MAKO': 'Mako Tsunami',
}

def clean(text):
    # Links may contain single brackets (e.g. "[bleep]") inside their display text.
    text = re.sub(r'\[\[([^\]|]*)(?:\|(.*?))?\]\]', lambda m: m.group(2) or m.group(1), text)
    text = text.replace('[[', '').replace(']]', '')
    text = re.sub(r'\{\{[^{}]*\}\}', '', text)
    text = re.sub(r'<[^>]+>', ' ', text)
    text = text.replace("'''", '').replace("''", '')
    text = html.unescape(text).replace('\ufffd', "'")
    return re.sub(r'\s+', ' ', text).strip()

def speaker_name(raw):
    raw = clean(raw).upper().strip(' :')
    key = re.sub(r'[^A-Z ]', '', raw).strip()
    for word in key.split():
        if word in canonical: return canonical[word]
    return raw.title()

def canon(text, number):
    text = text.replace('Mutou', 'Muto')
    if number < 41:
        # Continuity lock: Rebecca debuts in episode 41, so pre-debut credit lists
        # must not name her.
        text = text.replace('Rebecca Hawkins', 'a duelist').replace('Rebecca', 'the duelist').replace('Hawkins', '')
    return re.sub(r'\s+', ' ', text).strip()

def split_line(text):
    if len(text) <= MAX_LINE: return [text]
    parts, rest = [], text
    while len(rest) > MAX_LINE:
        cut = max(rest.rfind('. ', 0, MAX_LINE), rest.rfind('! ', 0, MAX_LINE), rest.rfind('? ', 0, MAX_LINE))
        if cut < 60: cut = rest.rfind(' ', 0, MAX_LINE)
        if cut < 40: cut = MAX_LINE
        parts.append(rest[:cut + 1].strip())
        rest = rest[cut + 1:].strip()
    if rest: parts.append(rest)
    return parts

def parse(path):
    """Return a list of (kind, speaker, text) with kind in heading/direction/line."""
    raw = path.read_text(encoding='utf8')
    raw = raw.split('==Transcript==', 1)[-1]
    raw = re.sub(r'\{\{[^{}]*\}\}', '', raw)
    items = []
    for line in raw.splitlines():
        line = line.strip()
        if not line: continue
        if re.match(r"^'''?(Cast|Date|Running Time)", line): continue
        heading = re.match(r'^==+\s*(.+?)\s*==+$', line)
        if heading:
            name = clean(heading.group(1))
            if name not in ('Transcript', 'Cast', 'Intro'): items.append(('heading', None, name))
            continue
        pattern = re.match(r"^\s*(?:\[\[[^\]|]+\|)?'''(?P<name>[^']+?)'''(?:\]\]|)\s*(?:\((?:''|)(?P<note>[^)]*?)(?:''|)\))?\s*:?\s*(?P<text>.*)$", line)
        if pattern and pattern.group('text').strip():
            name = pattern.group('name').strip()
            words = re.findall(r"[A-Za-z][A-Za-z'\-\.]*", name)
            if 0 < len(words) <= 4 and len(name) <= 24:
                items.append(('line', speaker_name(name), clean(pattern.group('text'))))
                continue
        text = clean(line)
        # Short scene-setting lines ("At school the next day", "On the boat") are
        # locations, not actions, so they switch the map just like a heading.
        if len(text) <= 45 and map_for(text):
            items.append(('heading', None, text))
        else:
            items.append(('direction', None, text))
    return [i for i in items if i[2]]

location_maps = [
    (('hospital',), 'yugi_hospital'),
    (('kaiba corp', 'kaiba\'s', 'arena', 'stadium', 'duel tower', 'headquarters'), 'yugi_kaibacorp'),
    (('shop', 'store', 'card shop', 'game shop'), 'yugi_shop'),
    (('yugi\'s room', 'bedroom', 'joey\'s room', 'living room', 'house', 'apartment'), 'yugi_room'),
    (('school', 'class', 'hallway', 'classroom', 'gym'), 'yugi_classroom'),
    (('boat', 'island', 'street', 'outside', 'park', 'kingdom', 'duel field', 'arena floor'), 'yugi_street'),
]

def map_for(location):
    low = location.lower()
    for keys, map_id in location_maps:
        if any(k in low for k in keys): return map_id
    return None

def matches_for(episode):
    rows = []
    path = Path('Assets/Resources/Series/Matches.txt')
    for line in path.read_text(encoding='utf8').splitlines():
        fields = line.strip().split('|')
        if line.startswith('#') or len(fields) < 5 or fields[0] != str(episode): continue
        rows.append(fields)
    return rows

LEADS = ('Yugi', 'Yami Yugi', 'Pharaoh', 'Atem')

def is_lead(side):
    return any(word in (side or '') for word in LEADS)

def match_scene(fields):
    if len(fields) == 6:
        return {'type': 'memory', 'memoryId': fields[5],
                'text': fields[1] + ' vs. ' + fields[2] + '   /   Memory Duel unlocked'}
    if is_lead(fields[1]):
        return {'type': 'duel', 'speaker': fields[1], 'opponent': fields[2],
                'rivalPreset': fields[3], 'deck': fields[4]}
    return {'type': 'talk', 'speaker': 'Narration',
            'text': 'Meanwhile, ' + fields[1] + ' faces ' + fields[2] + '.'}

def main():
    listing = json.loads((WIKI / 'listing.json').read_text(encoding='utf8'))
    by_number = {}
    for rows in listing.values():
        for row in rows: by_number[row['number']] = row

    files = {}
    for path in WIKI.glob('*.wiki'):
        if path.name[0].isdigit(): files[int(path.name[:3])] = path

    anime_titles = {e['number']: e['title'] for e in
        json.loads(Path('Docs/EpisodeSources/titles.json').read_text(encoding='utf8')).get('1_duel_monsters', [])}

    authored = []
    built = 0
    for abridged in sorted(files):
        row = by_number.get(abridged)
        if row is None or not row['original']: continue
        # Machine episodes follow the anime numbering: an Abridged episode is the
        # dialogue source for the anime episode(s) it parodies, anchored at the first.
        number = row['original'][0]
        if number in PROTECTED: continue
        items = parse(files[abridged])
        if not items: continue

        scenes = []
        current_map = None
        location = 'Domino City'
        for kind, speaker, text in items:
            if kind == 'heading':
                location = text
                mapped = map_for(text)
                duplicate = scenes and scenes[-1]['type'] == 'travel' and scenes[-1]['map'] == mapped
                if mapped and mapped != current_map and not duplicate:
                    scenes.append({'type': 'travel', 'map': mapped})
                    current_map = mapped
                continue
            if kind == 'direction':
                for chunk in split_line(canon(text, number)):
                    scenes.append({'type': 'talk', 'speaker': location, 'text': chunk})
                continue
            for chunk in split_line(canon(text, number)):
                scenes.append({'type': 'talk', 'speaker': speaker, 'text': chunk})

        # Insert the cataloged matches after the first mention of their duelist.
        pending = matches_for(number)
        for fields in reversed(pending):
            scene = match_scene(fields)
            names = [n for n in (fields[1], fields[2]) if n and n != 'Yugi']
            key = names[-1].split()[-1].lower() if names else 'yugi'
            position = len(scenes)
            for i, s in enumerate(scenes):
                if s['type'] == 'talk' and key in s['text'].lower(): position = i + 1; break
            scenes.insert(min(position, len(scenes)), scene)

        if not scenes or scenes[0]['type'] != 'travel':
            scenes.insert(0, {'type': 'travel', 'map': 'yugi_classroom'})
        merged = []
        for scene in scenes:
            if scene['type'] == 'travel' and merged and merged[-1]['type'] == 'travel':
                merged[-1] = scene
            else:
                merged.append(scene)
        scenes = merged

        title = anime_titles.get(number, 'Episode %d' % number)
        doc = {
            'id': '1_%d' % number, 'machine': 1, 'episode': number, 'series': 'Yu-Gi-Oh!',
            'protagonist': 'Yugi Muto', 'title': title, 'deckPreset': 'grandpa',
            'abridgedEpisode': abridged, 'abridgedTitle': row['title'],
            'scenes': scenes,
        }
        text = json.dumps(doc, ensure_ascii=False, indent=2)
        (SOURCE / ('1_%d.json' % number)).write_text(text, encoding='utf8')
        (MIRROR / ('1_%d.json' % number)).write_text(text, encoding='utf8')
        authored.append(number)
        built += 1

    (WIKI / 'authored.json').write_text(json.dumps(sorted(authored)), encoding='utf8')
    print('built', built, 'Abridged episodes into machine 1')

if __name__ == '__main__':
    main()
