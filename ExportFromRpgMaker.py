"""Export the RPG Maker MZ Duel World project into Unity-ready assets.

Reads RPGMaker/DuelWorld/data/Map*.json and img/, then writes:
  Assets/Resources/Series/Art/*.png   tileset and 4x2 character sheets
  Assets/Resources/Series/Maps/*.json simple map data for the Unity importer
"""
from pathlib import Path
import json, uuid, re

SRC = Path('RPGMaker/DuelWorld')
DST_ART = Path('Assets/Resources/Series/Art')
DST_MAPS = Path('Assets/Resources/Series/Maps')
DST_ART.mkdir(parents=True, exist_ok=True)
DST_MAPS.mkdir(parents=True, exist_ok=True)

meta_template = Path('Assets/Resources/Sprites/Actors/player.png.meta').read_text(encoding='utf8')

def copy_asset(src: Path, dst: Path):
    import shutil
    shutil.copy2(src, dst)
    meta_path = dst.parent / (dst.name + '.meta')
    # Keep Unity's stable asset identity when re-exporting; only new assets need a GUID.
    if meta_path.exists():
        return
    old = re.search(r'guid: ([0-9a-f]{32})', meta_template).group(1)
    meta = (meta_template.replace(old, uuid.uuid4().hex, 1)
            .replace('isReadable: 0', 'isReadable: 1')
            .replace('nPOTScale: 1', 'nPOTScale: 0'))
    meta_path.write_text(meta, encoding='utf8')

copy_asset(SRC / 'img/tilesets/DuelWorld_A2.png', DST_ART / 'Tiles_DuelWorld_A2.png')
for sprite in sorted((SRC / 'img/characters').glob('*.png')):
    copy_asset(sprite, DST_ART / ('Char_' + sprite.stem + '.png'))

index = []
for map_file in sorted((SRC / 'data').glob('Map*.json')):
    data = json.loads(map_file.read_text(encoding='utf8'))
    world = data['duelWorld']
    world['displayName'] = data['displayName']
    world['width'] = data['width']
    world['height'] = data['height']
    for gate in world.get('exits', []):
        x, y = gate['x'], gate['y']
        world['solid'][y][x] = 0
        if world['id'].startswith('gx_'):
            world['tiles'][y][x] = 23
    out = DST_MAPS / (world['id'] + '.json')
    out.write_text(json.dumps(world, ensure_ascii=False, separators=(',', ':')), encoding='utf8')
    index.append(world['id'])
    print('exported', world['id'], len(world['tiles'][0]), 'x', len(world['tiles']))

index.extend(p.stem for p in sorted(DST_MAPS.glob('*.json')) if p.stem != 'index' and p.stem not in index)
(DST_MAPS / 'index.json').write_text(json.dumps(index), encoding='utf8')
print('exporter done:', len(index), 'maps')
