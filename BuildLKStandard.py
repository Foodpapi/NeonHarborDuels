from pathlib import Path
import json,re,collections,statistics
C=collections.Counter
R=Path('Assets/Resources/Series')
W=Path('Docs/EpisodeSources/abridged')
B=json.loads((R/'Blocking.json').read_text())
docs=[json.loads((R/f'Scripts/1_{n}.json').read_text(encoding='utf8')) for n in B]
def raw(d):return next(W.glob('%03d_*.wiki'%d['abridgedEpisode'])).read_text(encoding='utf8')

import csv,html,urllib.parse as url
from itertools import groupby
D=Path('Docs')
notes={int(n):(int(i),m,r) for n,i,m,r in csv.reader((D/'LK_Readings.tsv').read_text(encoding='utf-8-sig').splitlines(),delimiter='\t')}
assert set(notes)==set(map(int,B))
listing={e['number']:e for rows in json.loads((W/'listing.json').read_text(encoding='utf8')).values() for e in rows}
patterns={
'Production':r'\b(?:plot|writers?|scripts?|animat\w+|dub(?:bed)?|episode|main character|screen ?time|spin.?off|voice actor|season|fourth wall|ratings|filler|series|audience|show is|this show|fan ?service|on.?screen|off.?screen|locali[sz]\w+|censor\w*|4kids)\b',
'Rule dispute':r'\b(?:rules?|cheat\w*|illegal|allowed|against the|can.t do that|makes? no sense|not how|doesn.t work)\b',
'Scale collision':r"children.s card game|saving the world|fate of|just (a |an )?(card|game|piece)|over a card|life or death|world (is |will )?(at stake|end)",
'Status':r'\b(?:rich|money|billionaire|screw the|company|corporation|owner|famous|CEO|poor|afford|wealth|worth|budget|buy|pay|expensive)\b',
'Literal correction':r'\b(?:actually|technically|literally|you mean|correction|what i meant|supposed to|in fact|that.s not|except|to be fair)\b',
'Denial':r"\b(?:never|i.m not|no way|impossible|can.t be|shut up|of course not|don.t you dare|whatever)\b",
'Relationship':r'\b(?:friends?(?:hip)?|brother|sister|father|mother|dad|mom|son|family|love|lonely|promise|grandpa|grandfather|betray\w*)\b',
'Danger':r'\b(?:soul|die|death|dead|save|shadow realm|kill\w*|revenge|destroy\w*|lose|losing|sacrifice|prison\w*)\b',
'Mechanics':r'\b(?:life points?|summon\w*|trap card|deck|activate|draw|attack|defen[sc]e|turn|graveyard|effect|monster card|spell card|magic card|star chips?)\b',
'Look or body':r'\b(?:hair|wig|height|tall|shirt|pants|costume|outfit|shoes?|voice|accent|helmet|mask|face|eyebrows?)\b',
'Sound or music':r'\b(?:music|sings?|singing|song|plays? in the background|sound effect|theme|scream\w*|yell\w*|hums?|laugh\w*|voiceover)\b|[♪♫🎵]',
'Cut or image':r'\b(?:cut(?:s)? (?:back |away |to)|fade\w*|zoom\w*|screen|camera|caption|montage|close.?up|pan[s ]|points to|appears|reveals?)\b',
'Memory cue':r'\b(?:flash.?backs?|remember|years ago|back to (?:the )?present|when i was|used to)\b',
'Interruption':r'interrupt|cut off|--|[—…]|\.\.\.\s*$',
'Emphasis':r'\b[A-Z]{4,}\b|[!?]{2,}|(.)\1{3,}',
'Question':r'\?',
'Stinger cue':r'\b(?:stinger|post.?(?:ending|credits))\b',
'Insult or profanity':r'\b(?:idiot|moron|loser|stupid|asshole|dumb\w*|crap|damn|hell|bitch|suck\w*|screw|f.ck\w*|sh.t|bloody)\b',
'Catchphrase cue':r"\bin america\b|super special awesome|screw the rules|attention.? duelists|nyeh|brooklyn rage|card games on motorcycles|heart of the cards|invisible gun|my voice|my hair|mind crush|believe in the"
}
rx={k:re.compile(v,0 if k=='Emphasis' else re.I) for k,v in patterns.items()}
aliases={'Star Wars':'star wars|jedi|darth vader|light ?saber|tatooine|obi.wan|skywalker|ackba?r','Pokémon':'pok.mon|pikachu|ash ketchum|team rocket','Star Trek':'star trek|klingon|picard|spock','Dragon Ball':'dragon ?ball|goku|vegeta|super saiyan','Titanic':'titanic|my heart will go on','Naruto':'naruto|sasuke|hokage','Nintendo / Mario':'nintendo|mario|luigi|bowser','Harry Potter':'harry potter|voldemort|hogwarts','Lord of the Rings':'lord of the rings|gandalf|frodo|mordor','Ace Attorney':'ace attorney|phoenix wright','Batman':'batman|gotham','The Matrix':'the matrix|morpheus','4Kids':'4kids|four kids entertainment','Yu-Gi-Oh! spinoff':'card games on motorcycles|yu.gi.oh.? gx|5d.s|jaden yuki','Internet platforms':'youtube|myspace|facebook|twitter|reddit|tumblr|wikipedia|google|4chan','Rocky':'rocky balboa|eye of the tiger','Beavis and Butt-Head':'beavis|butt.head|bunghole','SexyBack':'sexyback|sexy back|justin timberlake','Castlevania':'castlevania','Disney':'disney|mickey mouse','Pulp Fiction':'pulp fiction','Doctor Who':'doctor who|tardis|dalek','SpongeBob':'spongebob|bikini bottom','Simpsons':'simpsons|homer simpson','Marvel':'spider.man|avengers|wolverine|iron man','Metal Gear':'metal gear|solid snake'}
alias={k:re.compile(r'\b(?:'+v+r')\b',re.I) for k,v in aliases.items()}
def words(t):return re.findall(r"[a-z0-9]+(?:['’][a-z]+)?",t.lower())
def write(name,cols,data):
 with (D/name).open('w',encoding='utf-8-sig',newline='') as f:
  w=csv.writer(f);w.writerow(cols)
  for row in data:w.writerow([("'"+v if isinstance(v,str) and v.startswith(('=','@','+','-')) else v) for v in row])
def quant(seq):
 a=sorted(seq)
 return ' / '.join(str(a[round((len(a)-1)*q)]) for q in [.25,.5,.75])
def chunks(t,size):return [' '.join(t[i:i+size]) for i in range(len(t)-size+1)]
rows=[];refs=[];summary=[];voices=collections.defaultdict(list);spans=collections.defaultdict(set);titles={}
for d in docs:
 n=d['episode'];b=B[str(n)];a=d['scenes'];ep=d['abridgedEpisode'];t=raw(d);title=d['abridgedTitle']
 titles[n]=title
 def meta(key):
  hit=re.search(r"'''"+key+r":'''\s*([^\n]+)",t,re.I)
  return hit[1].strip() if hit else ''
 for ln,line in enumerate(t.splitlines(),1):
  for match in re.finditer(r'\[\[([^\]|]+)(?:\|(.*?))?\]\]|\[(https?://[^\s\]]+)(?:\s+([^\]]*))?\]',line):
   target=html.unescape(match[1] or match[3]).strip();display=match[2] or match[4] or target
   kind='Internal'
   low=target.lower()
   if low.startswith(('category:','file:','image:')):kind='Metadata'
   elif low.startswith(('wikipedia:','w:en:','wp:')) or 'wikipedia.org/' in low:kind='Encyclopedia'
   elif low.startswith('w:c:yugioh:') or 'yugioh.fandom' in low:kind='Franchise'
   elif low.startswith(('w:c:', 'w:')):kind='Cross-wiki'
   elif low.startswith('http'):kind='External'
   refs.append([n,ep,ln,kind,target,display,line[max(0,match.start()-35):match.start()].strip()[-35:]])
 st=0;prior='';run=[];start=len(rows);stage=b['stages'][0]
 for i,s in enumerate(a):
  if st+1<len(b['stages']) and b['stages'][st+1]['at']==i:st+=1;stage=b['stages'][st]
  src=b['overrides'].get(str(i),s)
  speaker=src.get('speaker','');txt=src.get('text') or s.get('opponent') or s.get('map','')
  txt=re.sub(r'\[https?://\S+\s+([^\]]+)\]',r'\1',txt)
  kind=s['type']
  if i in b['skip']:kind='omitted'
  elif kind=='talk':kind='speech' if speaker in b['speakers'] else 'direction'
  tags=[k for k,r in rx.items() if r.search(txt)] if kind in ('speech','direction') else []
  hints=[k for k,r in alias.items() if r.search(txt)] if tags or kind in ('speech','direction') else []
  tok=words(txt)
  if kind=='speech':
   voices[speaker].append((n,len(tok),tags))
   if prior and prior!=speaker and len(tok)<=5:tags.append('Short handoff')
   if prior==speaker:tags.append('Same speaker')
   prior=speaker;run.append(speaker)
   for size in range(4,min(9,len(tok)+1)):
    for g in chunks(tok,size):spans[g].add(n)
  note=notes[n][1] if notes[n][0]==i else ''
  rows.append([n,i,kind,speaker,stage['title'],int(stage['flash']),stage['tasks'].get(str(i),''),len(tok),', '.join(tags),', '.join(hints),note,txt])
 local=rows[start:];dialogue=[x for x in local if x[2]=='speech']
 leaders=C(run).most_common(3)
 assert local[notes[n][0]][2]=='speech' or local[notes[n][0]][2]=='direction'
 def events(k):return ', '.join(str(x[1]) for x in local if x[2]==k) or '-'
 summary.append([n,ep,title,','.join(map(str,listing[ep]['original'])),meta('Date'),meta('Running Time'),len(a),len(dialogue),sum(x[7] for x in dialogue),len(set(run)),', '.join(f'{k} ({v})' for k,v in leaders),len(b['stages']),sum(s['flash'] for s in b['stages']),sum(len(s['tasks']) for s in b['stages']),events('duel'),events('memory'),sum(x[0]==n for x in refs),*notes[n]])
# Prefer the longest recurring phrase when a shorter phrase has exactly the same episode support.
repeated={k:v for k,v in spans.items() if len(v)>=3}
for g,v in list(repeated.items()):
 tokens=g.split()
 for short in [' '.join(tokens[1:]),' '.join(tokens[:-1])]:
  if repeated.get(short)==v:repeated.pop(short)
repeated=sorted(repeated.items(),key=lambda item:(-len(item[1]),item[0]))
write('LK_Callbacks.csv',['Exact normalized span','Episode count','Machine episodes'],[(k,len(v),' '.join(map(str,sorted(v)))) for k,v in repeated])
write('LK_References.csv',['Machine','Abridged','Wiki line (1-based)','Link type','Target','Display','Preceding context'],refs)
write('LK_Episodes.csv',['Machine episode','Abridged','Title','Covered originals','Date as listed','Duration as listed','Source entries','Speech boxes','Speech words','Speaker labels','Top labels','Sets','Flashback sets','Local tasks','Lead duel indexes','Memory indexes','Wiki links','Focus index','Close reading','Writing operation'],summary)
write('LK_Voices.csv',['Label','Episodes','Speech boxes','Words','Words per box Q1 / median / Q3','Most frequent cues'],[(k,len(set(x[0] for x in v)),len(v),sum(x[1] for x in v),quant([x[1] for x in v]),', '.join(f'{a} ({b})' for a,b in C(y for x in v for y in x[2]).most_common(6))) for k,v in sorted(voices.items(),key=lambda z:-len(z[1]))])
print('Counts',len(rows),C(x[2] for x in rows),len(refs),C(x[3] for x in refs),len(voices),len(repeated))
print('Q',[(i,quant([s[i] for s in summary])) for i in [7,8,9,11,12,13,16]])
print('Speech',sum(x[7] for x in rows if x[2]=='speech'),quant([x[7] for x in rows if x[2]=='speech']))
print('Hints',sum(bool(x[9]) for x in rows))
for k in list(rx)+['Short handoff']:
 hits=[x for x in rows if k in x[8].split(', ')]
 print(k,len(hits),len({x[0] for x in hits}))
print([(k,len(v)) for k,v in repeated[:20]])
print('phases',[(lo,hi,quant([s[7] for s in summary if lo<=s[1]<=hi])) for lo,hi in [(3,19),(21,46),(47,63),(64,82),(83,89)]])


evidence=json.dumps([summary,rows,refs,[(k,sorted(v)) for k,v in repeated]],ensure_ascii=True,separators=(',',':')).replace('<',r'\u003c')
(D/'LK_Explorer.html').write_text((D/'LK_Explorer.template.html').read_text(encoding='utf-8-sig').replace('__EVIDENCE__',evidence),encoding='utf8')
(D/'LK_Cues.jsonl').write_text(''.join(json.dumps(dict(zip(['episode','index','kind','label','location','past','task','tokens','cues','possibleReferences','reading','text'],x)),ensure_ascii=False)+'\n' for x in rows),encoding='utf8')
for k in ('Short handoff','Production','Relationship','Question','Catchphrase cue'):
 print(k,sum(k in x[8] and x[2]=='speech' for x in rows))
for n in [3,19,40,74,104,144,196]:
 print(n,[x[4][:45] for x in refs if x[0]==n and x[3] in ('Encyclopedia','Cross-wiki')][:8])

