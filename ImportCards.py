"""Local card library importer. Python 3.8+, no downloads or dependencies."""
import json, sqlite3, sys, os, tempfile
from pathlib import Path

RACES="Warrior Spellcaster Fairy Fiend Zombie Machine Aqua Pyro Rock WingedBeast Plant Insect Thunder Dragon Beast BeastWarrior Dinosaur Fish SeaSerpent Reptile Psychic DivineBeast CreatorGod Wyrm Cyberse Illusion".split()
ATTR="EARTH WATER FIRE WIND LIGHT DARK DIVINE".split()
def flag(n,names):
    return names[n.bit_length()-1] if n>0 and n&(n-1)==0 and n.bit_length()<=len(names) else 'Unknown'
def rows(path):
    if path.suffix.lower()=='.cdb':
        db=sqlite3.connect(path.resolve().as_uri()+'?mode=ro',uri=True)
        try:
            db.execute('pragma trusted_schema=OFF')
            for id,name,desc,t,a,d,l,r,h,alias in db.execute('SELECT d.id,t.name,t.desc,d.type,d.atk,d.def,d.level,d.race,d.attribute,d.alias FROM datas d LEFT JOIN texts t ON d.id=t.id'):
                kind={17:'Normal Monster',4113:'Normal Tuner Monster'}.get(t)
                if not kind:
                    kind=next((label for bit,label in [(2,'Spell'),(4,'Trap'),(0x4000,'Token'),(0x4000000,'Link'),(0x800000,'Xyz'),(0x2000,'Synchro'),(64,'Fusion'),(128,'Ritual'),(0x1000000,'Pendulum'),(32,'Effect Monster')] if bit&t),'Other')
                yield dict(id=id,name=name,desc=desc,type=kind,atk=a,**{'def':d},level=l&255,race=flag(r,RACES),attribute=flag(h,ATTR),alias=alias,flags=t,packedLevel=l)
        finally:db.close()
    else:
        raw=json.loads(path.read_text(encoding='utf-8-sig'))
        if isinstance(raw,dict):raw=raw.get('data',raw.get('cards'))
        if not isinstance(raw,list):raise ValueError('Expected JSON array, data array or cards array')
        yield from raw

def build(paths,dest):
    cards={}; duplicates=0
    for path in paths:
        for raw in rows(path):
            num=int(raw['id'])
            if not 0<num<1000000000:raise ValueError('ID outside supported range: '+str(num))
            if num in cards:
                duplicates+=1
                continue
            name=str(raw.get('name') or ('#'+str(num)))
            typ=raw.get('type','')
            race=str(raw.get('race','')).replace('-','').replace(' ','')
            attr=str(raw.get('attribute','')).upper()
            stats=[raw.get(k) for k in ['level','atk','def']]
            playable=(typ in ('Normal Monster','Normal Tuner Monster') and not raw.get('alias') and
                race in RACES and race not in ('CreatorGod','Illusion') and attr in ATTR and
                all(type(n)==int and 0<=n<=100000 for n in stats) and 1<=stats[0]<=12)
            card=dict(id=1000000000+num,name=name,type='Monster',kind='Tuner' if 'Tuner' in typ else 'Normal',
                      text=str(raw.get('desc') or raw.get('text') or ''),level=stats[0],atk=stats[1],**{'def':stats[2]},attribute=attr,race=race) if playable else None
            cards[num]=dict(number=num,name=name,category=typ,description=str(raw.get('desc') or raw.get('text') or ''),
                stats=' / '.join(str(v) for v in [race,attr,*stats] if v not in (None,'')),card=card,source=raw)
    if not cards:raise ValueError('Empty input. Existing library left untouched.')
    dest.parent.mkdir(parents=True,exist_ok=True)
    with tempfile.NamedTemporaryFile('w',dir=dest.parent,encoding='utf8',delete=False) as f:
        json.dump({'entries':sorted(cards.values(),key=lambda x:x['name'].casefold())},f,ensure_ascii=False,allow_nan=False)
    os.replace(f.name,dest)
    print(len(cards),'catalogued,',sum(v['card'] is not None for v in cards.values()),'deck-ready,',duplicates,'duplicate IDs skipped')
if __name__=='__main__':
    root=Path(__file__).resolve().parent
    paths=[Path(p) for p in sys.argv[1:]] or [root/'cards.cdb']
    build(paths,root/'Assets/StreamingAssets/Sacred/local-library.json')
