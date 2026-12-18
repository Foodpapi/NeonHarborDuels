import json,re,pathlib
m=pathlib.Path('Assets/Scripts/Overworld/HarborMap.cs').read_text()
rows=re.findall(r'"([~.G:#=,DKWRTFLfSCBcx]{30,})"',m)
assert len(rows)==96
for i,(start,npcs) in enumerate([((20,13),[(14,9),(10,19)]),((2,12),[(12,16)]),((2,12),[(20,10)]),((2,12),[(20,10)])]):
 a=rows[i*24:i*24+24];assert all(len(r)==40 for r in a)
 seen=set();q=[start]
 while q:
  x,y=q.pop()
  if (x,y) in seen or (x,y) in npcs or a[y][x] in '~.WRTFLCKc':continue
  seen.add((x,y));q.extend([(x+1,y),(x-1,y),(x,y+1),(x,y-1)])
 assert all(any(abs(u-x)+abs(v-y)==1 for u,v in seen) for x,y in npcs)
 if i:assert (1,12) in seen
 if i<3:assert (38,12) in seen
 print(i,len(seen))
def graph(k):return json.loads(pathlib.Path('Assets/StreamingAssets/Dialogue/'+k+'.json').read_text())['nodes']
for public in [True,False]:
 flags=set()
 def resolve(g,k='start'):
  while k:
   n=g[k]
   if n.get('requiresFlag') and n['requiresFlag'] not in flags:k=n['elseNext'];continue
   if 'action' in n:flags.add(n['action'].split(':')[1])
   if not n.get('next'):return k,n
   k=n['next']
 for key,id in zip(['harbor_vendor','cranes_ro','sable','voss'],['ines','ro','sable','voss']):
  g=graph(key);k,n=resolve(g);assert k=='challenge' and any(c.get('action')=='duel:'+id for c in n['choices'])
  flags.add('beat_'+id)
 k,n=resolve(g);assert k=='decision'
 c=n['choices'][int(not public)]
 if 'action' in c:flags.add(c['action'].split(':')[1])
 resolve(g,c['next']);assert ('public_log' in flags)==public
 assert resolve(graph('old_ferryman'))[0]=='end' and 'homecoming' in flags
 print(flags)
