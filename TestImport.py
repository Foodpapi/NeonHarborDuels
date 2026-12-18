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
