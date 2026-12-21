"""Build an RPG Maker MZ project for Duel World machine 1.

Creates MZ-format tilesets (48px tiles) and character spritesheets (192x96, 4x2 frames)
plus MZ map JSON. The companion ExportFromRpgMaker.py turns these into Unity assets.
"""
from pathlib import Path
import json
from PIL import Image, ImageDraw

ROOT = Path('RPGMaker/DuelWorld')
(ROOT / 'data').mkdir(parents=True, exist_ok=True)
(ROOT / 'img/tilesets').mkdir(parents=True, exist_ok=True)
(ROOT / 'img/characters').mkdir(parents=True, exist_ok=True)

TILE = 48
COLS, ROWS = 16, 8

# --- tileset ------------------------------------------------------------------
ts = Image.new('RGBA', (TILE * COLS, TILE * ROWS), (0, 0, 0, 0))
palette = {
    1: ((72, 86, 120), (52, 64, 94)),    # classroom floor
    2: ((120, 92, 68), (88, 66, 48)),    # wall
    3: ((150, 104, 62), (110, 72, 42)),  # desk
    4: ((96, 104, 112), (72, 80, 90)),   # street road
    5: ((130, 132, 138), (104, 106, 112)), # stone
    6: ((92, 70, 58), (64, 46, 38)),     # bookshelf
    7: ((140, 108, 70), (104, 78, 50)),  # counter
    8: ((70, 132, 78), (48, 96, 56)),    # tree
    9: ((158, 78, 74), (120, 54, 52)),   # roof
    10: ((228, 196, 96), (190, 158, 66)), # lamp / light
}
for tid, (base, dark) in palette.items():
    x = (tid % COLS) * TILE
    y = (tid // COLS) * TILE
    d = ImageDraw.Draw(ts)
    d.rectangle((x, y, x + TILE - 1, y + TILE - 1), fill=base + (255,), outline=dark + (255,))
    if tid in (1, 4, 5):
        for k in range(0, TILE, 12):
            d.line((x + k, y, x + k, y + TILE), fill=dark + (160,))
            d.line((x, y + k, x + TILE, y + k), fill=dark + (160,))
    elif tid in (3, 6, 7):
        d.rectangle((x + 6, y + 10, x + TILE - 6, y + TILE - 6), fill=dark + (255,))
        d.rectangle((x + 10, y + 6, x + TILE - 10, y + 12), fill=base + (255,))
    elif tid == 8:
        d.ellipse((x + 8, y + 4, x + TILE - 8, y + TILE - 4), fill=base + (255,))
        d.rectangle((x + 21, y + 30, x + 28, y + TILE), fill=dark + (255,))
    elif tid == 9:
        d.polygon([(x, y + 24), (x + 24, y + 4), (x + 48, y + 24)], fill=base + (255,))
    elif tid == 10:
        d.ellipse((x + 16, y + 12, x + 32, y + 28), fill=base + (255,))
ts.save(ROOT / 'img/tilesets/DuelWorld_A2.png')

# --- character spritesheets ---------------------------------------------------
chars = {
    'Yugi':    ((28, 24, 58), (176, 48, 52), (240, 198, 158), True),
    'Joey':    ((120, 74, 40), (172, 52, 48), (238, 190, 150), False),
    'Kaiba':   ((224, 196, 96), (36, 72, 156), (238, 196, 158), False),
    'Tea':     ((116, 72, 48), (226, 96, 142), (240, 200, 166), False),
    'Grandpa': ((178, 180, 186), (108, 72, 140), (232, 190, 156), False),
    # Machine 2 - Duel Academy
    'Jaden':   ((92, 58, 34), (188, 148, 52), (238, 196, 158), True),
    'Alexis':  ((196, 168, 92), (72, 110, 168), (240, 200, 166), False),
    'Chazz':   ((64, 50, 44), (188, 188, 196), (236, 192, 154), False),
    'Zane':    ((176, 176, 182), (44, 52, 72), (236, 194, 158), False),
    'Bastion': ((110, 72, 48), (96, 142, 106), (236, 196, 162), False),
    'Syrus':   ((168, 132, 74), (196, 96, 76), (236, 194, 158), False),
}
for name, (hair, coat, skin, spiky) in chars.items():
    sheet = Image.new('RGBA', (TILE * 4, TILE * 2), (0, 0, 0, 0))
    for frame in range(8):
        col, row = frame % 4, frame // 4
        ox, oy = col * TILE, row * TILE
        d = ImageDraw.Draw(sheet)
        d.ellipse((ox + 10, oy + 40, ox + 38, oy + 46), fill=(0, 0, 0, 90))
        d.rectangle((ox + 16, oy + 24, ox + 32, oy + 44), fill=coat + (255,))
        d.rectangle((ox + 20, oy + 24, ox + 28, oy + 42), fill=(245, 245, 240, 255))
        d.ellipse((ox + 15, oy + 6, ox + 33, oy + 26), fill=skin + (255,))
        d.ellipse((ox + 14, oy + 4, ox + 34, oy + 18), fill=hair + (255,))
        if spiky:
            for k in range(4):
                d.polygon([(ox + 14 + k * 5, oy + 12), (ox + 16 + k * 5, oy + 1),
                           (ox + 20 + k * 5, oy + 12)], fill=hair + (255,))
        d.rectangle((ox + 19, oy + 15, ox + 21, oy + 17), fill=(20, 18, 26, 255))
        d.rectangle((ox + 27, oy + 15, ox + 29, oy + 17), fill=(20, 18, 26, 255))
        if frame >= 4:  # walking pose: shift legs
            d.rectangle((ox + 18, oy + 44, ox + 22, oy + 48), fill=(40, 38, 52, 255))
    sheet.save(ROOT / 'img/characters' / (name + '.png'))

# --- maps ---------------------------------------------------------------------
def blank(w, h, fill=0):
    return [[fill for _ in range(w)] for _ in range(h)]

def border(g, w, h, tile):
    for x in range(w): g[0][x] = tile; g[h-1][x] = tile
    for y in range(h): g[y][0] = tile; g[y][w-1] = tile

def classroom():
    w, h = 20, 15
    g = blank(w, h, 1)
    border(g, w, h, 2)
    for y in (4, 6, 8):
        for x in (3, 7, 11, 15): g[y][x] = 3
    npcs = [
        dict(id='joey', name='Joey Wheeler', x=5, y=11, sprite='Joey'),
        dict(id='kaiba', name='Seto Kaiba', x=14, y=11, sprite='Kaiba'),
        dict(id='tea', name='Tea Gardner', x=10, y=13, sprite='Tea'),
    ]
    exits = [dict(x=19, y=7, target='yugi_street', spawnX=2, spawnY=7)]
    return g, npcs, exits, (10, 11)

def street():
    w, h = 20, 15
    g = blank(w, h, 4)
    for x in (0, w-1):
        for y in range(h): g[y][x] = 5
    for y in (2, 3, 11, 12):
        for x in range(2, w-2): g[y][x] = 9
    npcs = []
    exits = [
        dict(x=0, y=7, target='yugi_classroom', spawnX=18, spawnY=7),
        dict(x=19, y=7, target='yugi_shop', spawnX=2, spawnY=7),
    ]
    return g, npcs, exits, (2, 7)

def shop():
    w, h = 20, 15
    g = blank(w, h, 1)
    border(g, w, h, 2)
    for y in (2, 4, 6):
        for x in (3, 7, 13, 17): g[y][x] = 6
    for x in range(6, 15): g[11][x] = 7
    npcs = [dict(id='grandpa', name='Sugoroku Mutou', x=10, y=5, sprite='Grandpa')]
    exits = [dict(x=0, y=7, target='yugi_street', spawnX=17, spawnY=7)]
    return g, npcs, exits, (3, 7)

def gx_campus():
    w, h = 20, 15
    g = blank(w, h, 1)
    border(g, w, h, 2)
    for y in (4, 6, 8):
        for x in (3, 7, 11, 15): g[y][x] = 3
    npcs = [
        dict(id='alexis', name='Alexis Rhodes', x=5, y=11, sprite='Alexis'),
        dict(id='chazz', name='Chazz Princeton', x=14, y=11, sprite='Chazz'),
        dict(id='syrus', name='Syrus Truesdale', x=10, y=13, sprite='Syrus'),
    ]
    exits = [dict(x=19, y=7, target='gx_arena', spawnX=2, spawnY=7)]
    return g, npcs, exits, (10, 11)

def gx_arena():
    w, h = 20, 15
    g = blank(w, h, 4)
    for x in (0, w-1):
        for y in range(h): g[y][x] = 5
    for y in (2, 3, 11, 12):
        for x in range(2, w-2): g[y][x] = 9
    npcs = [
        dict(id='zane', name='Zane Truesdale', x=10, y=5, sprite='Zane'),
        dict(id='bastion', name='Bastion Misawa', x=4, y=11, sprite='Bastion'),
    ]
    exits = [
        dict(x=0, y=7, target='gx_campus', spawnX=18, spawnY=7),
        dict(x=19, y=7, target='gx_dorm', spawnX=2, spawnY=7),
    ]
    return g, npcs, exits, (2, 7)

def gx_dorm():
    w, h = 20, 15
    g = blank(w, h, 1)
    border(g, w, h, 2)
    for y in (2, 4, 6):
        for x in (3, 7, 13, 17): g[y][x] = 6
    npcs = [dict(id='syrus', name='Syrus Truesdale', x=10, y=5, sprite='Syrus')]
    exits = [dict(x=0, y=7, target='gx_arena', spawnX=17, spawnY=7)]
    return g, npcs, exits, (3, 7)

SOLID = {2, 3, 5, 6, 7, 8, 9}
maps = [
    ('Map001.json', 'yugi_classroom', 'Domino City / Classroom', classroom()),
    ('Map002.json', 'yugi_street', 'Domino City / After School', street()),
    ('Map003.json', 'yugi_shop', 'Domino City / Grandpa’s Card Shop', shop()),
    ('Map004.json', 'gx_campus', 'Duel Academy / Campus', gx_campus()),
    ('Map005.json', 'gx_arena', 'Duel Academy / Arena', gx_arena()),
    ('Map006.json', 'gx_dorm', 'Duel Academy / Dormitory', gx_dorm()),
]
for filename, mid, name, (g, npcs, exits, start) in maps:
    h, w = len(g), len(g[0])
    solid = [[1 if g[y][x] in SOLID else 0 for x in range(w)] for y in range(h)]
    # MZ-shaped map file: standard fields plus a duelWorld block the exporter reads.
    data = {
        'displayName': name, 'tileId': 0, 'width': w, 'height': h, 'tilesetId': 1,
        'entities': [], 'devices': [], 'events': [],
        'data': [0] * (w * h * 4),
        'duelWorld': {
            'id': mid, 'tileSize': TILE, 'tileset': 'DuelWorld_A2',
            'tiles': g, 'solid': solid, 'npcs': npcs, 'exits': exits,
            'startX': start[0], 'startY': start[1],
        },
    }
    (ROOT / 'data' / filename).write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding='utf8')

(ROOT / 'game.json').write_text(json.dumps({
    'projectName': 'Duel World - Machine 1', 'gameTitle': 'Duel World',
    'tileSize': TILE, 'screenWidth': 1280, 'screenHeight': 720,
}, indent=2), encoding='utf8')

(ROOT / 'data/Tilesets.json').write_text(json.dumps([
    {'id': 1, 'displayName': 'DuelWorld_A2', 'tilesetName': 'DuelWorld_A2', 'flags': []}
], indent=2), encoding='utf8')

print('RPG Maker MZ project built at', ROOT)
