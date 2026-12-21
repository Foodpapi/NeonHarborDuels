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

# --- recognizable anime-cast spritesheets ------------------------------------
# These are newly drawn pixel-art interpretations, not copied frame art. Each
# 192x96 sheet has four directions in row 1 and walking variants in row 2.
chars = {
    'Yugi': dict(hair=(45,31,69), hair_hi=(136,56,103), hair_shadow=(30,24,49),
        fringe=(232,188,91), skin=(244,198,158), eyes=(116,57,113), jacket=(38,48,82),
        jacket_shade=(24,32,58), shirt=(234,226,211), pants=(48,49,69), shoes=(39,34,46),
        trim=(231,183,83), style='tricolor', outfit='school', accessory='puzzle'),
    'Joey': dict(hair=(213,165,73), hair_hi=(246,211,123), hair_shadow=(140,99,48),
        skin=(242,195,153), eyes=(76,111,139), jacket=(107,78,63), jacket_shade=(68,50,48),
        shirt=(233,219,184), pants=(53,67,84), shoes=(43,40,47), trim=(199,142,67),
        style='swept', outfit='school', accessory='collar'),
    'Kaiba': dict(hair=(104,78,63), hair_hi=(171,136,103), hair_shadow=(62,53,54),
        skin=(242,197,160), eyes=(87,151,172), jacket=(217,223,224), jacket_shade=(142,158,169),
        shirt=(66,135,159), pants=(54,81,105), shoes=(42,47,58), trim=(95,190,199),
        style='parted', outfit='longcoat', accessory='highcollar'),
    'Tea': dict(hair=(91,57,47), hair_hi=(154,101,76), hair_shadow=(54,39,39),
        skin=(245,202,171), eyes=(79,132,157), jacket=(195,83,113), jacket_shade=(125,55,87),
        shirt=(248,218,207), pants=(62,73,105), shoes=(52,43,54), trim=(233,166,158),
        style='bob', outfit='skirt', accessory='headband'),
    'Grandpa': dict(hair=(204,204,190), hair_hi=(244,236,207), hair_shadow=(137,146,151),
        skin=(236,190,153), eyes=(84,83,79), jacket=(83,88,112), jacket_shade=(50,59,83),
        shirt=(222,218,195), pants=(75,72,91), shoes=(45,43,52), trim=(144,116,164),
        style='elder', outfit='vest', accessory='glasses'),
    # Machine 2 - Duel Academy
    'Jaden': dict(hair=(99,62,43), hair_hi=(181,112,60), hair_shadow=(59,45,41),
        skin=(244,198,158), eyes=(72,109,151), jacket=(182,57,51), jacket_shade=(111,43,49),
        shirt=(240,198,97), pants=(50,54,72), shoes=(40,39,50), trim=(240,193,86),
        style='spike', outfit='academy', accessory='tie'),
    'Alexis': dict(hair=(217,187,112), hair_hi=(246,222,159), hair_shadow=(151,123,80),
        skin=(245,205,171), eyes=(79,122,165), jacket=(61,98,149), jacket_shade=(39,63,108),
        shirt=(239,235,218), pants=(53,67,91), shoes=(41,43,53), trim=(194,206,214),
        style='ponytail', outfit='academy', accessory='ribbon'),
    'Chazz': dict(hair=(40,38,44), hair_hi=(103,111,129), hair_shadow=(24,27,37),
        skin=(239,190,149), eyes=(116,83,119), jacket=(219,222,220), jacket_shade=(123,137,148),
        shirt=(49,53,70), pants=(54,61,80), shoes=(39,41,52), trim=(56,103,163),
        style='sharp', outfit='longcoat', accessory='cravat'),
    'Zane': dict(hair=(43,54,71), hair_hi=(103,139,157), hair_shadow=(27,36,53),
        skin=(235,188,154), eyes=(76,145,170), jacket=(49,59,83), jacket_shade=(28,37,60),
        shirt=(91,129,153), pants=(43,49,69), shoes=(35,37,49), trim=(97,181,197),
        style='long', outfit='longcoat', accessory='shoulder'),
    'Bastion': dict(hair=(65,51,44), hair_hi=(137,100,67), hair_shadow=(39,37,39),
        skin=(241,197,162), eyes=(79,118,141), jacket=(76,117,91), jacket_shade=(46,78,67),
        shirt=(219,224,207), pants=(51,67,72), shoes=(39,42,48), trim=(183,193,169),
        style='neat', outfit='academy', accessory='glasses'),
    'Syrus': dict(hair=(82,158,199), hair_hi=(157,210,230), hair_shadow=(47,103,153),
        skin=(242,193,157), eyes=(82,129,162), jacket=(169,58,54), jacket_shade=(111,43,53),
        shirt=(234,223,197), pants=(54,62,80), shoes=(40,41,51), trim=(232,177,89),
        style='round', outfit='academy', accessory='patch'),
}

def draw_character_frame(sheet, name, spec, frame):
    cell = Image.new('RGBA', (TILE, TILE), (0, 0, 0, 0))
    d = ImageDraw.Draw(cell)
    direction, walking = frame % 4, frame >= 4
    hair, hi, hair_dark = spec['hair'], spec['hair_hi'], spec['hair_shadow']
    skin, jacket, shade = spec['skin'], spec['jacket'], spec['jacket_shade']
    shirt, pants, shoes, trim = spec['shirt'], spec['pants'], spec['shoes'], spec['trim']
    outline=(31,29,39); shadow=(0,0,0,78)
    step=2 if walking else 0

    # Ground shadow, legs and shoes.
    d.ellipse((8,41,40,47), fill=shadow)
    if spec['outfit']=='skirt':
        d.polygon([(16,31),(32,31),(35,41),(13,41)], fill=jacket, outline=outline)
        d.rectangle((18-step,39,22-step,44), fill=skin)
        d.rectangle((27+step,39,31+step,44), fill=skin)
    else:
        d.polygon([(17,33),(23,33),(23-step,43),(17-step,44)], fill=pants, outline=outline)
        d.polygon([(25,33),(31,33),(31+step,44),(25+step,43)], fill=pants, outline=outline)
    d.rectangle((14-step,43,23-step,46), fill=shoes, outline=outline)
    d.rectangle((25+step,43,34+step,46), fill=shoes, outline=outline)
    d.line((15-step,44,21-step,44), fill=trim, width=1)

    # Jacket silhouette. Kaiba/Chazz/Zane have the distinctive long duelist coat.
    if spec['outfit']=='longcoat':
        d.polygon([(15,23),(20,21),(28,21),(34,24),(38,37),(34,44),(26,41),(24,34),
                   (21,42),(13,45),(10,37)], fill=jacket, outline=outline)
        d.polygon([(16,25),(20,28),(18,39),(13,41),(12,36)], fill=shade)
        d.polygon([(32,25),(36,28),(36,38),(32,40),(29,33)], fill=shade)
        d.polygon([(22,25),(27,25),(29,40),(24,43),(21,39)], fill=shade)
        d.line((24,27,25,39), fill=trim, width=2)
    else:
        d.polygon([(16,23),(20,21),(28,21),(33,23),(37,34),(33,39),(29,34),
                   (30,43),(18,43),(19,34),(14,39),(10,34)], fill=jacket, outline=outline)
        d.polygon([(14,28),(18,25),(20,36),(17,38),(12,35)], fill=shade)
        d.polygon([(32,26),(35,29),(36,35),(31,38),(29,34)], fill=shade)
        d.polygon([(21,25),(27,25),(29,40),(24,42),(20,39)], fill=shade)
    # Sleeves/hand pixel accents and the chest insert.
    d.rectangle((12,31,15,36), fill=jacket, outline=outline)
    d.rectangle((33,30,36,36), fill=jacket, outline=outline)
    d.rectangle((12,36,15,38), fill=skin); d.rectangle((33,36,36,38), fill=skin)
    d.polygon([(21,23),(24,26),(27,23),(26,32),(24,34),(22,31)], fill=shirt, outline=outline)
    d.line((24,27,24,34), fill=trim, width=1)
    if spec['outfit']=='academy':
        d.line((15,26,20,23), fill=trim, width=2); d.line((28,23,34,27), fill=trim, width=2)
    elif spec['outfit']=='vest':
        d.polygon([(17,25),(22,25),(24,39),(20,37)], fill=(115,105,134), outline=outline)
        d.polygon([(27,25),(30,25),(28,37),(25,39)], fill=(115,105,134), outline=outline)
    elif spec['outfit']=='longcoat':
        d.line((18,24,21,28), fill=trim, width=2); d.line((30,24,27,28), fill=trim, width=2)
    if walking:
        d.line((11,33,8,36), fill=jacket, width=3)
        d.line((36,33,39,31), fill=jacket, width=3)

    if direction == 3:  # Back view: hair silhouette and coat insignia.
        d.ellipse((15,6,33,26), fill=skin, outline=outline)
        d.polygon([(13,14),(11,8),(16,5),(19,2),(24,5),(29,2),(35,7),(34,16),
                   (32,22),(29,25),(29,15),(25,12),(21,16),(18,13),(16,22)], fill=hair, outline=outline)
        d.line((18,9,22,6), fill=hi, width=2); d.line((27,7,31,10), fill=hi, width=2)
        d.rectangle((18,29,30,30), fill=trim)
        d.point((24,30), fill=hi)
    else:
        # Face and ears.
        if direction in (1,2):
            d.ellipse((14,7,33,26), fill=skin, outline=outline)
            d.rectangle((15,14,17,19), fill=skin)
            d.polygon([(15,17),(11,19),(16,21)], fill=skin, outline=outline)
            d.point((20,16), fill=outline); d.point((20,17), fill=spec['eyes'])
            d.line((18,22,24,22), fill=(150,80,84), width=1)
        else:
            d.ellipse((14,7,34,26), fill=skin, outline=outline)
            d.rectangle((13,15,15,20), fill=skin); d.rectangle((33,15,35,20), fill=skin)
            d.rectangle((18,16,21,18), fill=outline); d.rectangle((28,16,31,18), fill=outline)
            d.point((20,16), fill=spec['eyes']); d.point((29,16), fill=spec['eyes'])
            d.line((20,22,28,22), fill=(160,82,84), width=1)

        style=spec['style']
        if style=='tricolor':
            d.polygon([(8,16),(6,8),(11,8),(13,2),(18,6),(23,0),(28,5),(36,2),(35,8),
                       (42,7),(39,15),(35,13),(33,21),(30,17),(28,12),(24,17),(21,12),
                       (17,18),(14,13),(11,21)], fill=hair, outline=outline)
            d.polygon([(9,11),(14,6),(17,9),(21,5),(24,9),(29,4),(33,8),(39,9),(36,13),
                       (32,12),(29,17),(26,12),(22,16),(19,12),(15,17),(12,13)], fill=hi)
            # Gold forelocks are the signature color-blocked silhouette.
            d.polygon([(13,10),(18,7),(20,12),(24,8),(27,13),(31,9),(34,13),
                       (31,16),(28,14),(24,18),(21,14),(17,18),(15,14)], fill=spec['fringe'], outline=(120,76,56))
        elif style=='swept':
            d.polygon([(10,17),(9,9),(15,6),(17,2),(22,7),(29,3),(34,7),(40,6),
                       (37,13),(33,14),(31,19),(28,14),(24,17),(21,12),(17,18),(14,14)], fill=hair, outline=outline)
            d.polygon([(13,10),(18,7),(22,9),(27,5),(32,8),(37,8),(34,11),(29,10),
                       (26,14),(22,12),(18,16)], fill=hi)
        elif style=='parted':
            d.polygon([(10,16),(9,8),(15,5),(20,3),(24,7),(29,4),(35,7),(39,12),
                       (35,13),(32,18),(30,12),(26,15),(24,11),(20,15),(17,12),(14,20)], fill=hair, outline=outline)
            d.polygon([(14,9),(20,5),(24,8),(29,6),(35,9),(37,12),(31,10),(27,13),
                       (23,11),(19,14),(16,13)], fill=hi)
        elif style=='bob':
            d.polygon([(11,19),(11,9),(16,5),(22,3),(29,5),(35,10),(36,20),
                       (34,27),(30,29),(29,19),(25,15),(22,18),(18,14),(16,24),(13,27)], fill=hair, outline=outline)
            d.polygon([(14,11),(18,6),(23,7),(27,6),(33,11),(30,13),(26,12),(23,16),
                       (19,13),(16,17)], fill=hi)
            d.line((13,9,34,9), fill=spec['trim'], width=2)
        elif style=='elder':
            d.polygon([(10,16),(9,9),(14,5),(18,7),(21,2),(25,7),(30,3),(35,8),(38,7),
                       (37,16),(34,14),(32,19),(29,14),(25,16),(22,12),(18,17),(15,13)], fill=hair, outline=outline)
            d.polygon([(12,9),(18,6),(21,4),(25,9),(30,5),(36,10),(32,11),(28,9),
                       (24,13),(20,10),(16,14)], fill=hi)
            d.line((18,23,21,25,24,24,27,25,30,23), fill=(211,209,194), width=3)
            d.line((19,22,23,22), fill=hair_dark, width=1)
        elif style=='spike':
            d.polygon([(9,16),(7,9),(13,9),(14,3),(20,7),(24,1),(28,7),(35,3),
                       (34,9),(41,7),(37,15),(33,13),(30,18),(26,13),(22,17),(19,12),
                       (15,18),(12,14)], fill=hair, outline=outline)
            d.polygon([(12,10),(17,8),(20,10),(24,5),(27,10),(34,6),(37,9),(31,11),
                       (28,15),(24,11),(20,15),(17,12)], fill=hi)
        elif style=='ponytail':
            d.ellipse((30,4,42,20), fill=hair, outline=outline)
            d.polygon([(11,17),(11,9),(16,5),(22,3),(29,5),(35,9),(33,15),
                       (29,12),(26,16),(22,12),(19,17),(15,14),(13,22)], fill=hair, outline=outline)
            d.polygon([(15,9),(20,6),(25,7),(31,8),(28,11),(24,10),(20,14),(17,12)], fill=hi)
            d.line((31,13,39,12), fill=spec['trim'], width=2)
        elif style=='sharp':
            d.polygon([(9,17),(7,10),(13,8),(11,3),(19,6),(22,1),(27,6),(35,3),
                       (34,10),(41,9),(37,15),(33,13),(30,19),(26,13),(22,16),(18,12),
                       (14,19)], fill=hair, outline=outline)
            d.polygon([(13,9),(19,7),(22,9),(27,6),(33,7),(37,10),(31,10),
                       (28,14),(24,11),(19,14),(16,12)], fill=hi)
        elif style=='long':
            d.polygon([(11,18),(10,9),(16,4),(22,3),(29,5),(35,9),(35,19),
                       (33,28),(30,32),(28,19),(25,13),(22,17),(18,13),(16,23),(13,29)], fill=hair, outline=outline)
            d.polygon([(14,9),(19,5),(24,7),(30,7),(34,11),(29,11),(26,14),
                       (22,11),(18,15)], fill=hi)
        elif style=='neat':
            d.polygon([(12,16),(12,9),(16,5),(23,3),(29,5),(35,8),(36,13),
                       (31,12),(27,15),(23,12),(19,15),(16,13)], fill=hair, outline=outline)
            d.polygon([(15,9),(20,6),(25,6),(31,8),(34,10),(28,10),(24,13),
                       (20,11),(17,14)], fill=hi)
        elif style=='round':
            d.ellipse((11,3,36,20), fill=hair, outline=outline)
            d.polygon([(12,14),(16,7),(21,10),(25,5),(29,9),(34,7),(35,15),
                       (31,13),(29,18),(25,13),(21,18),(18,14),(14,20)], fill=hair, outline=outline)
            d.polygon([(15,9),(20,7),(24,9),(28,7),(33,10),(29,12),(25,10),
                       (21,14),(17,12)], fill=hi)

        # Face framing locks and defining accessories.
        if style not in ('elder','bob'):
            d.polygon([(12,13),(15,14),(15,22),(13,25),(11,20)], fill=hair, outline=outline)
            d.polygon([(32,13),(35,14),(36,21),(33,25),(31,20)], fill=hair, outline=outline)
        accessory=spec['accessory']
        if accessory=='headband': d.line((13,10,34,10), fill=spec['trim'], width=2)
        if accessory=='glasses':
            d.rectangle((16,15,22,19), outline=(85,94,99), width=1); d.rectangle((27,15,33,19), outline=(85,94,99), width=1); d.line((22,17,27,17), fill=(85,94,99), width=1)
        if accessory=='highcollar':
            d.polygon([(17,22),(21,23),(19,29),(15,26)], fill=trim, outline=outline)
            d.polygon([(31,22),(27,23),(29,29),(34,26)], fill=trim, outline=outline)
        if accessory=='shoulder':
            d.rectangle((31,26,37,29), fill=(92,113,138), outline=outline)
            d.point((34,27), fill=trim)
        if accessory=='puzzle':
            d.line((21,23,24,28,27,23), fill=trim, width=1)
            d.polygon([(22,29),(24,27),(27,29),(24,33)], fill=(229,181,73), outline=(105,74,45))
        if accessory=='tie': d.polygon([(23,27),(25,27),(26,32),(24,35),(22,32)], fill=(216,174,75), outline=outline)
        if accessory=='cravat': d.polygon([(22,26),(26,26),(28,31),(24,35),(20,31)], fill=(48,67,105), outline=outline)
        if accessory=='ribbon':
            d.polygon([(14,7),(9,4),(11,10)], fill=trim, outline=outline)
            d.polygon([(14,7),(18,3),(17,10)], fill=trim, outline=outline)
        if accessory=='patch':
            d.rectangle((29,29,33,33), fill=(77,133,184), outline=outline)
            d.line((31,30,31,32), fill=(235,220,175), width=1)

    if direction == 2:  # Mirror the side-facing pose for the opposite direction.
        cell=cell.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    col, row = frame % 4, frame // 4
    sheet.alpha_composite(cell, (col*TILE, row*TILE))

for name, spec in chars.items():
    sheet=Image.new('RGBA',(TILE*4,TILE*2),(0,0,0,0))
    for frame in range(8): draw_character_frame(sheet,name,spec,frame)
    sheet.save(ROOT/'img/characters'/(name+'.png'))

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
