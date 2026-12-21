"""Craft one RPG-Maker-style event script per anime episode.

Titles come from Wikipedia (factual, CC BY-SA; see Docs/EpisodeSources). The scene
dialogue is newly written here - no copyrighted transcript text is copied. Each script
is a sequence of talk / walk / duel events the series worlds play through.
"""
from pathlib import Path
import json, re, uuid

root = Path('RPGMaker/DuelWorld/data/EpisodeScripts')
unity = Path('Assets/Resources/Series/Scripts')
root.mkdir(parents=True, exist_ok=True)
unity.mkdir(parents=True, exist_ok=True)

counts = [int(x.strip()) for x in re.search(
    r'Counts\s*=\s*\{([^}]*)\}', Path('Assets/Scripts/Crown/Simulation.cs').read_text(encoding='utf8')
).group(1).split(',')]
titles = json.loads(Path('Docs/EpisodeSources/titles.json').read_text(encoding='utf8'))

series = [
    ('1_duel_monsters', 'Yu-Gi-Oh!', 'Yugi Muto', 'Joey Wheeler', 'grandpa'),
    ('2_gx', 'Yu-Gi-Oh! GX', 'Jaden Yuki', 'Chazz Princeton', 'academy'),
    ('3_5ds', "Yu-Gi-Oh! 5D's", 'Yusei Fudo', 'Jack Atlas', 'mechanic'),
    ('4_zexal', 'Yu-Gi-Oh! ZEXAL', 'Yuma Tsukumo', 'Kaito Tenjo', 'menkheru'),
    ('5_arcv', 'Yu-Gi-Oh! ARC-V', 'Yuya Sakaki', 'Reiji Akaba', 'performer'),
    ('6_vrains', 'Yu-Gi-Oh! VRAINS', 'Yusaku Fujiki', 'Revolver', 'synthetic'),
    ('7_sevens', 'Yu-Gi-Oh! SEVENS', 'Yuga Ohdo', 'Luke Jerald', 'host'),
    ('8_go_rush', 'Yu-Gi-Oh! GO RUSH!!', 'Yudias Velgear', 'Zuwijo', 'gia'),
]

meta_template = Path('Assets/Resources/Crown/Episodes.txt.meta').read_text(encoding='utf8')
old_guid = re.search(r'guid: ([0-9a-f]{32})', meta_template).group(1)

written = 0
for m, (key, label, hero, rival, deck) in enumerate(series):
    known = {e['number']: e['title'] for e in titles.get(key, [])}
    for n in range(1, counts[m] + 1):
        title = known.get(n, 'Episode %d' % n)
        if m == 0 and n == 1:
            scenes = [
                {'type': 'talk', 'speaker': hero, 'text': 'Another day at school. I still cannot believe this is my life.'},
                {'type': 'talk', 'speaker': rival, 'text': 'Hey, Yugi! Class is over. How about a duel? I have been waiting all day.'},
                {'type': 'duel', 'opponent': rival, 'deck': 'story', 'label': 'Joey Wheeler'},
                {'type': 'talk', 'speaker': 'Seto Kaiba', 'text': 'Did I hear that right? Your grandfather owns a card shop? I will be there after school.'},
                {'type': 'walk', 'to': 'yugi_shop', 'label': "Walk to Grandpa's card shop after school"},
                {'type': 'duel', 'opponent': 'Sugoroku Mutou', 'deck': 'story', 'label': 'Grandpa'},
            ]
        else:
            scenes = [
                {'type': 'talk', 'speaker': hero, 'text': '%s — episode %d. The machine drops you into the middle of it.' % (label, n)},
                {'type': 'talk', 'speaker': rival, 'text': '%s steps into your path. "%s" — that is what this episode is about. Are you ready to duel?' % (rival, title)},
                {'type': 'duel', 'opponent': rival, 'deck': 'story', 'label': title},
                {'type': 'walk', 'to': rival, 'label': 'Walk to ' + rival},
                {'type': 'talk', 'speaker': hero, 'text': 'The duel is over. Another piece of this life is yours. The machine is already loading the next episode.'},
            ]
        doc = {
            'id': '%d_%d' % (m + 1, n), 'machine': m + 1, 'episode': n,
            'series': label, 'protagonist': hero, 'title': title,
            'deckPreset': deck, 'scenes': scenes,
        }
        text = json.dumps(doc, ensure_ascii=False)
        (root / ('%d_%d.json' % (m + 1, n))).write_text(text, encoding='utf8')
        target = unity / ('%d_%d.json' % (m + 1, n))
        target.write_text(text, encoding='utf8')
        meta = target.parent / (target.name + '.meta')
        if not meta.exists():
            meta.write_text(meta_template.replace(old_guid, uuid.uuid4().hex, 1), encoding='utf8')
        written += 1

(unity / 'index.json').write_text(json.dumps({'count': written}, indent=1), encoding='utf8')
print('crafted', written, 'episode scripts')
