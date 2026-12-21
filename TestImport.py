import tempfile,sqlite3,json
from pathlib import Path
from ImportCards import build
with tempfile.TemporaryDirectory() as tmp:
 p=Path(tmp);db=p/'test.cdb';out=p/'lib.json'
 conn=sqlite3.connect(db)
 conn.executescript('create table datas(id integer,type integer,atk integer,def integer,level integer,race integer,attribute integer,alias integer);create table texts(id integer,name text,desc text);')
 conn.executemany('insert into datas values(?,?,1800,1200,4,1,2,0)',((i,[17,4113,33,2,4][i%5]) for i in range(1,20001)))
 conn.executemany('insert into texts values(?,?,?)',((i,'Test '+str(i),'Synthetic') for i in range(1,20001)))
 conn.commit();conn.close()
 src=p/'cards.json'
 src.write_text(json.dumps({'data':[{'id':1,'name':'duplicate'},{'id':20001,'name':'Demo','type':'Normal Monster','race':'Sea Serpent','attribute':'WATER','level':4,'atk':1250,'def':800}]}))
 build([db,src],out)
 data=json.loads(out.read_text())['entries']
 assert len(data)==20001
 ids=[e['card']['id'] for e in data if e['card']]
 assert len(ids)==len(set(ids))==8001 and min(ids)>1000000000
 assert next(e for e in data if e['number']==1)['card']['kind']=='Tuner'
 assert next(e for e in data if e['number']==20001)['card']['race']=='SeaSerpent'
 before=out.read_bytes();src.write_text('[]')
 try:build([src],out)
 except ValueError:pass
 else:raise AssertionError()
 assert out.read_bytes()==before
 print('Import checks passed')
from ImportCards import discover
with tempfile.TemporaryDirectory() as tmp:
 folder=Path(tmp)/'Downloads'/'yugioh-cards-staging'
 for sub in ('pics','script/official','db'): (folder/sub).mkdir(parents=True)
 (folder/'pics/00123.JPG').touch()
 (folder/'script/official/c123.lua').touch()
 (folder/'db/cards.json').write_text(json.dumps([dict(id=123,type='Effect Monster',name='Test')]))
 paths,art,scripts=discover(folder)
 build(paths,folder/'local-library.json',art,scripts)
 row=json.loads((folder/'local-library.json').read_text())['entries'][0]
 assert row['image']=='pics/00123.JPG' and row['scriptFound'] and row['card'] is None
 assert discover(folder)[0]==paths
 print('External staging checks passed')

# Exercise the actual no-argument Windows launcher entry point from a different cwd.
import subprocess, sys, shutil
with tempfile.TemporaryDirectory() as tmp:
 root=Path(tmp)/'project with spaces'
 root.mkdir()
 tool=root/'ImportCards.py'
 shutil.copyfile(Path(__file__).with_name('ImportCards.py'),tool)
 for name in ['Assests','Assets']:
    folder=root/name/'Cards'
    (folder/'pics').mkdir(parents=True)
    (folder/'pics/123.png').touch()
    (folder/'cards.json').write_text(json.dumps([dict(id=123,name=name,type='Normal Monster',race='Warrior',attribute='LIGHT',atk=900,level=4,**{'def':800})]))
    subprocess.run([sys.executable,str(tool)],check=True,cwd=tmp)
    dest=folder/'local-library.json'
    card=json.loads(dest.read_text())['entries'][0]
    assert card['name']==name and card['image']=='pics/123.png'
    assert card['card']['id']==1000000123
    before=dest.read_bytes()
    (folder/'cards.json').write_text('invalid')
    assert subprocess.run([sys.executable,str(tool)],cwd=tmp,capture_output=True).returncode!=0
    assert dest.read_bytes()==before
 assert not (root/'Assets/StreamingAssets/Sacred/local-library.json').exists()
 print('Both project locations and failure recovery passed')

with tempfile.TemporaryDirectory() as tmp:
 folder=Path(tmp)
 bad=folder/'metadata.cdb'
 db=sqlite3.connect(bad)
 db.execute('create table metadata(key text)')
 db.close()
 (folder/'empty.cdb').touch()
 (folder/'broken.cdb').write_bytes(b'not sqlite')
 export=folder/'cards.json'
 export.write_text('[{"id":123,"name":"Example","type":"Spell"}]')
 assert discover(folder)[0]==[export]
 good=folder/'real.cdb'
 db=sqlite3.connect(good)
 db.executescript('create table datas(id,type,atk,def,level,race,attribute,alias);create table texts(id,name,desc);insert into datas values(123,17,800,900,3,1,1,0);insert into texts values(123,"Example","");')
 db.close()
 assert discover(folder)[0]==[good]
 dest=folder/'local-library.json'
 build([bad,good],dest)
 assert json.loads(dest.read_text())['entries'][0]['name']=='Example'
 good.unlink()
 export.unlink()
 try: discover(folder)
 except ValueError as e: assert 'No usable card data' in str(e)
 else: raise AssertionError('invalid databases accepted')
 print('Mixed database and JSON recovery passed')
