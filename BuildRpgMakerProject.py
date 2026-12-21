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

# --- original pixel-art tileset ----------------------------------------------
# Tile IDs are intentionally small and stable: RpgArt.Render addresses this sheet
# as a 16-column, 48px grid. Maps below refer to these same IDs.
ts = Image.new('RGBA', (TILE * COLS, TILE * ROWS), (12, 18, 32, 255))
def tile(tid, base, edge=None):
    x, y = (tid % COLS) * TILE, (tid // COLS) * TILE
    d = ImageDraw.Draw(ts)
    d.rectangle((x, y, x + TILE - 1, y + TILE - 1), fill=base + (255,))
    if edge:
        d.rectangle((x, y, x + TILE - 1, y + TILE - 1), outline=edge + (255,))
    return x, y, d

# Interior flooring and furniture.
for tid, base, shade in [(1,(104,74,58),(81,55,45)), (17,(118,83,62),(91,61,48)),
                         (20,(91,69,59),(69,51,48)), (30,(83,58,76),(57,42,65))]:
    x,y,d=tile(tid,base,shade)
    for yy in range(y+2,y+TILE,12):
        d.line((x+1,yy,x+TILE-2,yy),fill=shade+(255,),width=2)
        offset=12 if ((yy-y)//12)%2 else 0
        for xx in range(x+offset+5,x+TILE,24): d.line((xx,yy+2,xx,yy+10),fill=(139,101,72,255))
# School / shop walls.
x,y,d=tile(2,(47,60,83),(27,38,58))
d.rectangle((x+2,y+4,x+TILE-3,y+TILE-5),fill=(78,91,112,255))
d.line((x+3,y+14,x+TILE-4,y+14),fill=(108,119,132,255),width=2)
d.line((x+3,y+40,x+TILE-4,y+40),fill=(31,43,62,255),width=3)
# Student desk: warm wooden top with metal legs.
x,y,d=tile(3,(54,48,48),(30,31,39))
d.rectangle((x+5,y+8,x+TILE-6,y+30),fill=(153,102,59,255),outline=(77,51,39,255),width=2)
d.line((x+8,y+14,x+TILE-9,y+14),fill=(190,136,80,255),width=2)
d.rectangle((x+10,y+31,x+14,y+43),fill=(47,53,66,255)); d.rectangle((x+34,y+31,x+38,y+43),fill=(47,53,66,255))
# City road, sidewalk, shop shelves, counter, foliage, facade and street lamp.
x,y,d=tile(4,(48,55,68),(38,44,56))
for i in range(9):
    px=x+((i*23+7)%44)+2; py=y+((i*17+11)%44)+2
    d.point((px,py),fill=(67,73,82,255))
x,y,d=tile(5,(161,155,143),(119,118,118))
d.line((x,y+TILE-5,x+TILE,y+TILE-5),fill=(205,195,170,255),width=3)
d.line((x+23,y,x+23,y+TILE-6),fill=(139,137,132,255),width=1)
x,y,d=tile(6,(70,48,43),(39,33,39))
d.rectangle((x+4,y+4,x+TILE-5,y+TILE-5),fill=(96,61,45,255),outline=(39,31,33,255),width=3)
for yy in (y+14,y+25,y+36):
    d.line((x+6,yy,x+TILE-7,yy),fill=(155,111,68,255),width=2)
    for xx,col in zip((x+9,x+15,x+22,x+30,x+37),((180,63,68),(68,120,158),(218,171,73),(105,152,103),(143,92,153))):
        d.rectangle((xx,yy-7,xx+4,yy-2),fill=col+(255,))
x,y,d=tile(7,(112,67,43),(53,39,37))
d.rectangle((x+2,y+9,x+TILE-3,y+22),fill=(165,103,58,255),outline=(80,49,37,255),width=2)
d.rectangle((x+5,y+24,x+TILE-6,y+TILE-4),fill=(83,51,43,255))
d.line((x+5,y+31,x+TILE-6,y+31),fill=(142,86,50,255),width=2)
x,y,d=tile(8,(54,103,72),(36,75,55))
for cx,cy,r,col in [(14,16,11,(70,143,87)),(29,13,12,(47,125,75)),(23,29,13,(83,153,89))]:
    d.ellipse((x+cx-r,y+cy-r,x+cx+r,y+cy+r),fill=col+(255,))
d.rectangle((x+21,y+31,x+27,y+TILE),fill=(105,73,48,255))
x,y,d=tile(9,(121,66,62),(74,44,54))
for yy in (y+12,y+28,y+44):
    d.line((x+1,yy,x+TILE-2,yy),fill=(86,48,53,255),width=2)
    for xx in range(x+(8 if yy==y+28 else 2),x+TILE,16): d.line((xx,yy-7,xx,yy),fill=(174,92,76,255),width=2)
x,y,d=tile(10,(45,53,66),(28,34,47))
d.rectangle((x+22,y+19,x+26,y+TILE),fill=(38,43,54,255)); d.ellipse((x+14,y+5,x+34,y+24),fill=(251,207,108,255),outline=(171,118,62,255),width=2)
# Purpose-built details used to break up broad rooms and streets.
x,y,d=tile(11,(32,72,67),(19,42,45)); d.rectangle((x+3,y+5,x+TILE-4,y+TILE-8),fill=(35,98,82,255),outline=(147,102,61,255),width=3); d.line((x+8,y+34,x+39,y+34),fill=(204,210,183,255),width=2)
x,y,d=tile(12,(65,79,99),(33,43,61)); d.rectangle((x+5,y+6,x+TILE-6,y+TILE-7),fill=(121,172,191,255),outline=(202,177,125,255),width=4); d.line((x+24,y+10,x+24,y+40),fill=(57,83,104,255),width=3)
x,y,d=tile(13,(126,131,132),(82,91,99)); d.line((x,y+24,x+TILE,y+24),fill=(99,105,111,255),width=2); d.line((x+24,y,x+24,y+TILE),fill=(99,105,111,255),width=2)
x,y,d=tile(14,(48,55,68),(38,44,56)); d.rectangle((x+5,y+21,x+TILE-6,y+26),fill=(220,187,105,255))
x,y,d=tile(15,(174,161,139),(120,116,113)); d.rectangle((x+2,y+2,x+TILE-3,y+TILE-3),outline=(208,194,165,255),width=2); d.line((x+3,y+TILE-7,x+TILE-3,y+TILE-7),fill=(119,116,112,255),width=2)
x,y,d=tile(16,(79,54,49),(42,36,43)); d.rectangle((x+4,y+5,x+TILE-5,y+TILE-4),fill=(55,106,133,255),outline=(190,139,82,255),width=3); d.line((x+24,y+7,x+24,y+TILE-6),fill=(202,173,124,255),width=2)
x,y,d=tile(18,(61,53,50),(38,36,42)); d.ellipse((x+12,y+7,x+36,y+25),fill=(151,97,55,255),outline=(72,48,41,255),width=2); d.rectangle((x+17,y+24,x+31,y+38),fill=(105,70,48,255)); d.line((x+19,y+37,x+16,y+45),fill=(40,43,52,255),width=3); d.line((x+29,y+37,x+33,y+45),fill=(40,43,52,255),width=3)
x,y,d=tile(19,(61,63,79),(37,40,56)); d.rectangle((x+5,y+6,x+TILE-5,y+TILE-7),fill=(181,126,75,255),outline=(43,42,53,255),width=3); d.rectangle((x+10,y+11,x+TILE-10,y+TILE-12),fill=(68,94,106,255)); d.line((x+12,y+18,x+35,y+18),fill=(231,207,153,255),width=2)
x,y,d=tile(21,(77,49,44),(39,32,38));
for i,col in enumerate(((177,65,72),(65,126,159),(207,164,68),(85,143,99),(143,91,157),(204,118,58))):
    xx=x+4+i*7; d.rectangle((xx,y+8,xx+5,y+39),fill=col+(255,)); d.line((xx+1,y+12,xx+4,y+12),fill=(235,213,173,255),width=1)
x,y,d=tile(22,(138,83,48),(71,45,39)); d.rectangle((x+2,y+5,x+TILE-3,y+18),fill=(189,126,65,255)); d.line((x+3,y+20,x+TILE-4,y+20),fill=(59,43,42,255),width=3)
x,y,d=tile(23,(56,59,78),(31,37,55)); d.rectangle((x+10,y+4,x+TILE-11,y+TILE-2),fill=(127,76,53,255),outline=(207,162,96,255),width=3); d.ellipse((x+31,y+24,x+35,y+28),fill=(245,207,112,255))
x,y,d=tile(24,(54,103,72),(36,75,55));
for cx,cy,col in [(12,16,(236,194,108)),(33,31,(223,121,144)),(29,10,(242,221,145))]:
    d.line((x+cx,y+20,x+cx,y+42),fill=(81,143,78,255),width=2); d.ellipse((x+cx-4,y+cy-4,x+cx+4,y+cy+4),fill=col+(255,))
x,y,d=tile(25,(51,92,67),(34,62,53)); d.rectangle((x+22,y+25,x+27,y+TILE),fill=(103,70,46,255));
for cx,cy,r in [(13,13,12),(30,14,13),(22,27,13)]: d.ellipse((x+cx-r,y+cy-r,x+cx+r,y+cy+r),fill=(53,128,78,255),outline=(37,91,62,255),width=2)
x,y,d=tile(26,(97,73,73),(53,46,59));
for xx in (5,28):
    d.rectangle((x+xx,y+8,x+xx+13,y+27),fill=(62,110,136,255),outline=(190,154,104,255),width=2); d.line((x+xx+6,y+10,x+xx+6,y+25),fill=(211,177,122,255),width=1)
d.line((x,y+37,x+TILE,y+37),fill=(142,96,78,255),width=3)
x,y,d=tile(27,(55,61,72),(41,47,57));
for yy in range(y+3,y+TILE,11): d.rectangle((x+4,yy,x+TILE-5,yy+5),fill=(224,211,181,255))
x,y,d=tile(28,(54,103,72),(36,75,55)); d.ellipse((x+13,y+13,x+35,y+35),fill=(73,145,81,255)); d.ellipse((x+19,y+19,x+22,y+22),fill=(236,199,113,255)); d.ellipse((x+29,y+27,x+32,y+30),fill=(236,199,113,255))
x,y,d=tile(29,(48,55,68),(38,44,56)); d.line((x+22,y+2,x+22,y+10),fill=(226,194,116,255),width=3); d.line((x+22,y+18,x+22,y+27),fill=(226,194,116,255),width=3); d.line((x+22,y+35,x+22,y+45),fill=(226,194,116,255),width=3)
x,y,d=tile(31,(44,47,68),(27,30,49)); d.rectangle((x+4,y+8,x+TILE-5,y+TILE-5),fill=(66,77,101,255),outline=(220,165,95,255),width=2); d.text((x+11,y+17),'CARD',fill=(255,220,143,255))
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
    # Avoid rewriting unchanged generated actor art on every tileset/map rebuild.
    if (ROOT / 'img/characters' / (name + '.png')).exists():
        continue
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
    for y in range(h): g[y][0] = g[y][w-1] = 2
    for x in range(w): g[0][x] = g[h-1][x] = 2
    for x in range(2, 6): g[1][x] = 12
    for x in range(14, 18): g[1][x] = 12
    for x in range(7, 13): g[1][x] = 11
    for y in (4, 7, 10):
        for x in (3, 7, 12, 16):
            g[y][x] = 3
            g[y+1][x] = 18
    for x in range(4, 16): g[12][x] = 17
    g[14][10] = 23
    g[7][19] = 23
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
    # Two building rows frame a broad, walkable sidewalk and a marked city road.
    for x in range(w):
        g[0][x] = g[1][x] = 9
        g[2][x] = g[3][x] = 26
        g[4][x] = g[10][x] = 5
        g[11][x] = g[12][x] = 9
        g[13][x] = g[14][x] = 26
    for x in range(w):
        g[5][x] = g[9][x] = 5
    for x in range(0, 3):
        for y in range(6, 9): g[y][x] = 27
    for x in range(17, 20):
        for y in range(6, 9): g[y][x] = 27
    for x in range(3, 17):
        g[7][x] = 14
    for x in (4, 5, 14, 15):
        g[2][x] = 16
        g[12][x] = 16
    g[1][9] = g[1][10] = 31
    npcs = []
    exits = [
        dict(x=0, y=7, target='yugi_classroom', spawnX=18, spawnY=7),
        dict(x=19, y=7, target='yugi_shop', spawnX=2, spawnY=7),
    ]
    return g, npcs, exits, (2, 7)

def shop():
    w, h = 20, 15
    g = blank(w, h, 20)
    for y in range(h): g[y][0] = g[y][w-1] = 2
    for x in range(w): g[0][x] = g[h-1][x] = 2
    for y in (2, 4, 6):
        for x in (2, 5, 14, 17):
            g[y][x] = 6
            g[y][x+1] = 21
    for x in range(5, 15):
        g[10][x] = 7
        g[11][x] = 22
    for x in range(7, 13): g[1][x] = 19
    g[7][0] = 23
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
YUGI_SOLID = SOLID | {11, 12, 16, 18, 19, 21, 22, 25, 26, 31}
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
    solid_ids = YUGI_SOLID if mid.startswith('yugi_') else SOLID
    if mid == 'yugi_street':
        solid_ids = solid_ids - {5, 8}  # sidewalks/grass are walkable in the overworld
    solid = [[1 if g[y][x] in solid_ids else 0 for x in range(w)] for y in range(h)]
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
