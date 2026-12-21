from pathlib import Path
import json,collections,math,re
from PIL import Image
root=Path('Assets/Resources/Crown')
def read(name):return [s.split('|') for s in (root/(name+'.txt')).read_text(encoding='utf8').splitlines()]
story=read('Story')
route=read('Route')
rivals=json.loads((root/'Rivals.txt').read_text())
defs={c['id']:c for c in json.loads(Path('Assets/StreamingAssets/Sacred/cards.json').read_text())['cards']}
assert {s[1] for s in story}=={f.stem for f in (root/'Actors').glob('*.png')}
cursor=1;duels=[];rooms=collections.defaultdict(list)
for r,id,a,b,x,y,kind,goal in route:
 assert cursor==int(a) and int(b)>=int(a) and id in [s[1] for s in story[int(a)-1:int(b)]]
 cursor=int(b)+1
 rooms[int(r)].append((int(x),int(y)))
 if kind in ('ines','ro','voss','sable','boss'):
  duels.append('boss' if kind=='boss' else id)
 else: assert kind in '- repair waiver ask knock light cut listen choice'.split()
assert cursor==len(story)+1 and set(duels)==set(rivals)-{"sorn"}
assert len({tuple(sorted(d['mainDeck'])) for d in rivals.values()})==len(rivals)
for name,d in rivals.items():
 main=d['mainDeck'];extra=d['extraDeck']
 assert 40<=len(main)<=60 and len(extra)<=15 and max(collections.Counter(main+extra).values())<=3
 for i in main+extra:assert (i in extra)==(defs[i].get('kind') in ('Link','Fusion','Synchro','Xyz'))
assert set(rooms)==set(range(9))
for r,points in rooms.items():
 Image.open(root/'Maps'/f'{r}.jpg').verify()
 reachable=set();queue=[(640,575)]
 while queue:
  x,y=queue.pop()
  if (x,y) in reachable or not (165<=x<=1115 and 252<=y<=594):continue
  if any(math.hypot(x-u,y-v)<50 for u,v in points):continue
  reachable.add((x,y))
  queue.extend([(x+10,y),(x-10,y),(x,y+10),(x,y-10)])
 marker=(195 if r%2==0 else 1085,540)
 assert any(math.dist(marker,q)<76 for q in reachable)
 for pos in points:
  assert any(math.dist(q,marker)>76 and math.dist(q,pos)<105 and min(points,key=lambda p:math.dist(p,q))==pos for q in reachable),(r,pos)
print(len(story),'lines;',len(route),'beats;',len(rooms),'maps;',len(duels),'distinct decks. All interactions and keepsakes reachable.')
src=Path('Assets/Scripts/Crown/Simulation.cs').read_text(encoding='utf8')
counts=[int(x.strip()) for x in re.search(r'Counts\s*=\s*\{([^}]*)\}',src).group(1).split(',')]
presetMatch=re.search(r'presets\s*=\s*\{([^}]*)\}',src)
presets=[s.strip().strip('"') for s in presetMatch.group(1).split(',')] if presetMatch else []
assert len(counts)==8
assert len(presets) in (0,8)
episodes=read('Episodes')
assert len(episodes)==sum(counts),(len(episodes),sum(counts))
offset=0
for m,count in enumerate(counts):
 block=episodes[offset:offset+count]
 heroes={row[0] for row in block}
 assert len(heroes)==1 and (root/'Actors'/f'{next(iter(heroes))}.png').exists(),(m,heroes)
 for n,row in enumerate(block):
  assert len(row)==5
  hero,enemy,title,opening,closing=row
  assert enemy in rivals and enemy not in ('sorn','boss'),(m,n,enemy)
  assert (root/'Actors'/f'{enemy}.png').exists(),(m,n,enemy)
  assert all((opening,title,closing)) and title.startswith(f'Episode {n+1} —'),(m,n)
 offset+=count
assert len({row[2] for row in episodes})==len(episodes)
assert all(x in rivals for x in presets)
assert [r[6] for r in route if r[1]=='sorn']==['-','boss']
print(f'Eight simulations, {len(episodes)} unique playable episodes, all portraits and templates resolved; no early Sorn duel.')
