import re,json,collections,pathlib
from PIL import Image
root=pathlib.Path('Assets')
cards=json.loads((root/'StreamingAssets/Sacred/cards.json').read_text())['cards']
ids={c['id']:c for c in cards}
assert len(ids)==len(cards)
def verify(name,deck,extra):
 print(name,len(deck),len(extra))
 assert 40<=len(deck)<=60 and len(extra)<=15
 assert max(collections.Counter(deck+extra).values())<=3
 for i in deck+extra:assert (ids[i].get('kind') in ['Fusion','Link','Synchro','Xyz'])==(i in extra)
for name,v in json.loads((root/'StreamingAssets/Sacred/opponents.json').read_text()).items():verify(name,v['mainDeck'],v['extraDeck'])
decks={name:list(map(int,re.findall(r'\d+',re.sub('//.*','',t)))) for name,t in re.findall(r'int\[\] (\w+) = new\[\]\s*{([^}]+)',(root/'Scripts/Sacred/SacredDecks.cs').read_text())}
for n in ['Player','Ai']:verify(n,decks[n+'Main'],decks[n+'Extra'])
for p in root.rglob('*.png'):
 im=Image.open(p);im.load()
 if p.parent.name=='Actors':assert im.getchannel('A').getextrema()==(0,255)
for p in root.rglob('*.cs'):
 s=p.read_text(encoding='utf8');assert s.count('{')==s.count('}'),p
print('assets verified',len(list(root.rglob('*.png'))))
