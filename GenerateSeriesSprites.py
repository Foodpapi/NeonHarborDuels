"""Generate original 64x64 top-down character sprites for the Duel World series worlds."""
from pathlib import Path
import uuid
from PIL import Image, ImageDraw

out = Path('Assets/Resources/Sprites/Actors')
out.mkdir(parents=True, exist_ok=True)

# name: (hair, shirt, jacket, skin, spiky)
characters = {
    'yugi':    ((28, 24, 58), (245, 245, 240), (176, 48, 52), (240, 198, 158), True),
    'joey':    ((120, 74, 40), (245, 245, 238), (172, 52, 48), (238, 190, 150), False),
    'kaiba':   ((224, 196, 96), (250, 250, 250), (36, 72, 156), (238, 196, 158), False),
    'grandpa': ((178, 180, 186), (232, 226, 216), (108, 72, 140), (232, 190, 156), False),
    'tea':     ((116, 72, 48), (226, 96, 142), (226, 96, 142), (240, 200, 166), False),
}

meta_template = Path('Assets/Resources/Sprites/Actors/player.png.meta').read_text(encoding='utf8')

for name, (hair, shirt, jacket, skin, spiky) in characters.items():
    im = Image.new('RGBA', (64, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse((14, 55, 50, 62), fill=(0, 0, 0, 90))          # shadow
    d.rectangle((20, 31, 44, 57), fill=jacket + (255,))       # body
    d.rectangle((27, 31, 37, 55), fill=shirt + (255,))        # shirt
    d.rectangle((17, 34, 21, 53), fill=skin + (255,))         # arms
    d.rectangle((43, 34, 47, 53), fill=skin + (255,))
    d.ellipse((20, 9, 44, 36), fill=hair + (255,))            # hair back
    d.ellipse((22, 15, 42, 37), fill=skin + (255,))           # face
    d.ellipse((20, 8, 44, 26), fill=hair + (255,))            # hair front
    if spiky:
        for x in (19, 25, 31, 37, 43):
            d.polygon([(x - 4, 14), (x, 2), (x + 4, 14)], fill=hair + (255,))
        d.polygon([(30, 4), (35, 2), (33, 12)], fill=(196, 52, 56, 255))  # red streak
    else:
        if name == 'kaiba':
            d.rectangle((18, 14, 24, 40), fill=hair + (255,))
            d.rectangle((40, 14, 46, 40), fill=hair + (255,))
        if name == 'grandpa':
            d.ellipse((18, 26, 46, 42), fill=hair + (255,))   # beard
            d.ellipse((22, 16, 42, 34), fill=skin + (255,))
        if name == 'tea':
            d.ellipse((42, 24, 54, 38), fill=hair + (255,))   # ponytail
    d.rectangle((25, 24, 28, 26), fill=(24, 20, 30, 255))     # eyes
    d.rectangle((36, 24, 39, 26), fill=(24, 20, 30, 255))
    d.line((29, 32, 35, 32), fill=(150, 80, 70, 255), width=1)
    im.save(out / (name + '.png'))

    meta = meta_template.replace('624904d57cece3746a48e261be0bcd77', uuid.uuid4().hex, 1)
    (out / (name + '.png.meta')).write_text(meta, encoding='utf8')

print('Generated', len(characters), 'character sprites')
