"""Local card library importer. Python 3.8+, no downloads or dependencies."""
import time, stat, json, sqlite3, sys, os, tempfile
from pathlib import Path

RACES="Warrior Spellcaster Fairy Fiend Zombie Machine Aqua Pyro Rock WingedBeast Plant Insect Thunder Dragon Beast BeastWarrior Dinosaur Fish SeaSerpent Reptile Psychic DivineBeast CreatorGod Wyrm Cyberse Illusion".split()
ATTR="EARTH WATER FIRE WIND LIGHT DARK DIVINE".split()
def flag(n,names):
    return names[n.bit_length()-1] if n>0 and n&(n-1)==0 and n.bit_length()<=len(names) else 'Unknown'
CARD_QUERY='SELECT d.id,t.name,t.desc,d.type,d.atk,d.def,d.level,d.race,d.attribute,d.alias FROM datas d LEFT JOIN texts t ON d.id=t.id'

def rows(path):
    if path.suffix.lower()=='.cdb':
        db=sqlite3.connect(path.resolve().as_uri()+'?mode=ro',uri=True)
        try:
            db.execute('pragma trusted_schema=OFF')
            for id,name,desc,t,a,d,l,r,h,alias in db.execute(CARD_QUERY):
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

def staging():
    root=Path(__file__).resolve().parent
    for candidate in (root/'Assets'/'Cards', root/'Assests'/'Cards'):
        if candidate.is_dir(): return candidate
    return Path.home()/'Downloads'/'yugioh-cards-staging'

def usable_database(path):
    """Probe read-only before preferring a CDB over JSON exports."""
    try:
        db=sqlite3.connect(path.resolve().as_uri()+'?mode=ro',uri=True)
        try:
            db.execute('PRAGMA trusted_schema=OFF')
            tables=[r[0] for r in db.execute("SELECT name FROM sqlite_master WHERE type='table'")]
            missing={'datas','texts'}-{name.lower() for name in tables}
            if missing:
                raise ValueError("missing "+", ".join(sorted(missing))+
                                 "; tables found: "+(", ".join(tables[:12]) or "none"))
            if db.execute(CARD_QUERY+' LIMIT 1').fetchone() is None:
                raise ValueError("empty datas table")
            return True
        finally:
            db.close()
    except (sqlite3.Error,ValueError,OSError) as error:
        print(f"Skipping {path}: {error}")
        return False

def discover(folder,require_cards=True):
    folder=Path(folder)
    todo=[folder]
    dbs=[]; exports=[]; art={}; scripts=set()
    total=0
    last=time.monotonic()
    def priority(path):
        return (len(path.parts),str(path).lower())
    def rank(image):
        return ('thumbnail' in image.lower(),image.count('/'),image.lower())
    while todo:
        directory=todo.pop()
        with os.scandir(directory) as items:
            for item in items:
                total+=1
                if total%5000==0 or time.monotonic()-last>=2:
                    print(f'Scanned {total:,} entries | {len(art):,} images | {len(scripts):,} scripts | {directory}',flush=True)
                    last=time.monotonic()
                if item.is_dir(follow_symlinks=False):
                    if os.name=='nt' and item.stat(follow_symlinks=False).st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT:
                        continue
                    todo.append(Path(item.path))
                    continue
                name=item.name.lower()
                stem,ext=os.path.splitext(name)
                if ext not in ('.cdb','.json','.png','.jpg','.jpeg','.lua') or not item.is_file(follow_symlinks=False):
                    continue
                if ext=='.cdb' and require_cards:
                    dbs.append(Path(item.path))
                elif name in ('cards.json','cardinfo.json','yugioh-cards.json','card_data.json'):
                    exports.append(Path(item.path))
                elif ext in ('.jpg','.jpeg','.png') and stem.isdecimal():
                    n=int(stem)
                    image=Path(item.path).relative_to(folder).as_posix()
                    if n not in art or rank(image)<rank(art[n]): art[n]=image
                elif ext=='.lua' and stem.startswith('c') and stem[1:].isdecimal():
                    scripts.add(int(stem[1:]))
    print(f'Scan complete: {total:,} entries, {len(dbs)} databases, {len(exports)} JSON exports.',flush=True)
    paths=[]
    for path in sorted(dbs,key=priority):
        print('Checking',path,flush=True)
        if usable_database(path): paths.append(path)
    if not paths: paths=sorted(exports,key=priority)
    if require_cards and not paths:raise ValueError('No usable card data. Expected a .cdb with datas and texts, or cards.json/cardinfo.json under '+str(folder))
    return paths,art,scripts

def build(paths,dest,art=None,scripts=None):
    art=art or {}
    scripts=scripts or set()
    cards={}; duplicates=0
    for path in paths:
        if path.suffix.lower()=='.cdb' and not usable_database(path): continue
        print('Reading',path)
        for index,raw in enumerate(rows(path),1):
            if index%2000==0: print(f"Read {index:,} records | {len(cards):,} unique cards so far",flush=True)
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
            cards[num]=dict(number=num,image=art.get(num),scriptFound=num in scripts,name=name,category=typ,description=str(raw.get('desc') or raw.get('text') or ''),
                stats=' / '.join(str(v) for v in [race,attr,*stats] if v not in (None,'')),card=card,source=raw)
    if not cards:raise ValueError('Empty input. Existing library left untouched.')
    print(f"Writing {len(cards):,} cards to {dest}",flush=True)
    dest.parent.mkdir(parents=True,exist_ok=True)
    with tempfile.NamedTemporaryFile('w',dir=dest.parent,encoding='utf8',delete=False) as f:
        json.dump({'entries':sorted(cards.values(),key=lambda x:x['name'].casefold())},f,ensure_ascii=False,allow_nan=False)
    os.replace(f.name,dest)
    print(len(cards.keys() & art.keys()),'images and',len(cards.keys() & scripts),'script IDs matched (scripts not executed)')
    print(len(cards),'catalogued,',sum(v['card'] is not None for v in cards.values()),'deck-ready,',duplicates,'duplicate IDs skipped')
def main(args):
    root=Path(__file__).resolve().parent
    folder=staging()
    if len(args)==1 and Path(args[0]).is_dir():
        folder=Path(args[0]).resolve()
        if folder!=staging().resolve():
            raise ValueError('Move the collection to Assets/Cards, then run ImportCards.bat without arguments.')
        args=[]
    if not args and folder.is_dir():
        print('Scanning',folder)
        paths,art,scripts=discover(folder)
        dest=folder/'local-library.json'
        build(paths,dest,art,scripts)
    else:
        paths=[Path(p).resolve() for p in args] or [root/'cards.cdb']
        if not all(p.is_file() for p in paths):
            raise ValueError('Place your database in Assets/Cards or specify a valid .cdb or JSON file.')
        dest=root/'Assets/StreamingAssets/Sacred/local-library.json'
        if folder.is_dir():
            _,art,scripts=discover(folder,require_cards=False)
            dest=folder/'local-library.json'
            build(paths,dest,art,scripts)
        else:
            build(paths,dest)
    print('Saved',dest)

if __name__=='__main__':
    try: main(sys.argv[1:])
    except (OSError,ValueError,KeyError,TypeError,sqlite3.Error) as e:
        sys.exit('Import failed: '+str(e))
