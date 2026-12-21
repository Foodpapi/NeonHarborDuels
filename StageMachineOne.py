"""Build a separate blocking track. Never rewrite imported dialogue or duel data."""
from pathlib import Path
import json,re,uuid
from collections import Counter,deque
ROOT=Path('Assets/Resources/Series')
# Source scene numbers, including the original travel and duel cues.
routes={
3:'roof 6:joey 13:school 19:yard 42:pier 51:ship 57:hold 62:ship 66:cabin 70:ship 75:sea 81:cabin 84:ship',
4:'ship 11:shore 23:forest 27:field',6:'forest 11:field',7:'shore 30:forest 76:hideout 88:ship 94:field',
9:'forest 18:field 35:forest 48:field',11:'camp 40:field 51:forest 57:field',13:'camp 36:forest 102:grave',
14:'forest 22:field',16:'forest 19:castle 38:forest 41:helipad 86:castle',
17:'camp 35:forest 46:grave 62:cave 69:grave 107:cave',19:'cave 23:dungeon 25:forest 42:maze 59:dungeon 63:maze',
22:'yard 39:castle 54:roof 60:gate 65:roof',25:'gate 19:castle 75:gate',28:'gate 4:dining 58:hall',29:'arena 17:street 29:arena',
35:'arena 83:mind',40:'castle 56:mind 80:arena 112:hospital',43:'lab 19:virtual 32:shop 36:room 55:forest 62:street 72:castle 77:dining 88:virtual',
46:'street 17:school 52:dice 84:street 87:dice 105:street 107:dice',50:'room 12:street 27:warehouse',
52:'street 14:mansion 29:room 39:museum 105:limo',53:'school 16:yard 33:room 50:park 65:arena',54:'corp 18:museum 45:lab',
55:'yard 12:street 31:shop 43:alley 52:hospital 56:alley',56:'alley 94:street',58:'hospital 10:street 88:hospital',
60:'street 28:warehouse',63:'street 52:hospital 69:street 96:hospital 109:street',65:'roof 29:street 35:mind 53:street 56:museum',
68:'street 14:aquarium 69:alley 77:aquarium 110:alley',70:'roof 44:office 48:alley 67:corp 84:roof',74:'chopper',
75:'chopper 12:pier 27:street 32:pier 38:street 45:pier 61:street 70:pier',79:'grave 60:street 112:office',
80:'street 24:park',81:'stadium 50:blimp 102:cabin 130:dining',82:'blimp 71:office 80:blimp',
85:'blimp 53:cabin 58:deck 63:cabin 70:deck 74:cabin 130:cabin 139:deck',86:'deck',90:'deck 48:hospital 57:deck',
93:'deck',95:'cabin 13:control 125:cabin 133:mind',96:'blimp 33:mind 60:deck',
98:'blimp 45:hangar 79:virtual',99:'swamp 49:orphanage 58:swamp 65:orphanage 87:valley 93:swamp',
102:'ice 38:valley 56:ice',104:'valley 17:mansion 27:court 51:office 62:court',
106:'field 66:desert 90:field',108:'highway 66:hall 77:bar 88:highway',110:'virtual 54:bridge 71:valley 88:cabin 101:virtual',
111:'desert 66:virtual',114:'park 43:lab 62:virtual',119:'virtual 33:hangar 39:control 59:hangar',
122:'cabin 36:tower 97:ward 149:tower',125:'tower 70:cabin 73:tower 95:cabin 102:tower',
129:'ward 36:lift 38:tower 64:blimp 73:tower 154:ward 164:tower',135:'deck 26:tower',137:'tower 201:cabin 207:tower',
143:'tower 95:cabin 108:kitchen 118:cockpit 122:engine 130:chopper',144:'street 7:joey 15:street 18:pier',
145:'atlantis 7:street 26:school 35:street 52:museum 64:street',147:'shop 25:street 48:museum 186:shop',148:'studio 222:shop',
149:'hangar 50:arena',151:'limo 12:shop 18:gas 59:cliff',152:'gas 16:studio 45:jet 49:desert 108:studio',
154:'studio 83:desert',156:'bridge 45:highway 49:bridge',159:'camp 24:trailer 39:chopper 52:camp 102:office',
160:'train 33:rail 40:train 46:lair 57:rail',163:'wreck 57:cliff 62:valley',164:'valley 42:ruins',
165:'valley 25:rail 47:highway 58:desert',166:'jet 8:desert 32:jet 40:cockpit 52:jet',
168:'street 15:chopper 34:hangar',169:'alley 39:trailer 55:alley 67:trailer 81:alley 163:trailer 175:highway',
174:'lair 37:temple',177:'lair 11:chopper 34:temple 139:cosmos 183:temple',182:'temple 23:atlantis 44:temple 160:island',
185:'city 23:diner 63:park 132:street 148:dome',187:'dome 8:stands 28:dome',189:'dining 15:zoo 39:park 60:dome',
190:'dome 7:hall 9:stands 16:hall 40:dome',192:'dome 8:control 29:dome',194:'dome',196:'hall 15:dome 226:control 236:dome'}
# [first, first present scene), location and viewpoint. Split montages and interruptions.
past={
3:'22-25:school 28-31:yard 37-40:pool 90-93:park:Joey',4:'21-22:pool:Joey',6:'21-32:shore:Joey',7:'48-60:mansion:Mokuba',
16:'6-11:school 23-37:school:Joey 70-82:stadium:Keith',19:'29-36:orphanage:Mokuba',
22:'14-23:diner:Tea 23-26:school:Tea 26-36:studioDance:Tea 46-47:mansion:Mokuba 47-48:gate:Mokuba 48-49:dungeon:Mokuba',
35:'7-10:shop',40:'35-41:gallery:Pegasus 41-47:ruins:Pegasus',43:'106-108:castle',46:'95-99:studio:Duke',
52:'57-67:egypt:Pharaoh',54:'32-34:egypt 38-41:temple',58:'60-62:orphanage:Kaiba',68:'87-88:boat:Mako',
74:'16-21:corp 23-25:castle 25-30:room 30-36:ship 36-41:field 41-51:shore 51-55:forest 55-59:field 59-63:helipad 63-66:grave 66-69:maze 69-74:gate 74-78:castle 78-82:arena 82-92:mind 96-101:shop 101-103:virtual 103-106:dice 110-116:warehouse 116-119:museum 119-126:park 126-133:corp 133-140:street 140-144:warehouse 144-146:street 146-148:field 148-150:museum 150-154:aquarium 154-157:roof 162-164:pier 170-173:pier',
75:'89-98:school:Joey',79:'52-60:grave:Keith',85:'77-86:ruins:Shadi 97-120:tomb:Shadi',86:'26-86:tomb:Odion 90-94:tomb:Odion',
93:'92-96:town:Kaiba 101-105:egypt:Kaiba',95:'30-77:tomb:Ishizu 77-96:desert:Marik 96-122:tomb:Ishizu',99:'7-15:shore',104:'66-74:desert:Joey',
106:'70-79:lab 86-89:lab',108:'124-178:office:Kaiba',110:'162-170:mansion:Noah',
114:'27-29:valley:Joey 107-111:dungeon:Mokuba 111-114:mansion:Mokuba 114-118:office:Mokuba 118-123:park:Mokuba',
122:'100-148:tomb:Marik',125:'65-68:street:Joey',129:'208-212:school 212-216:corp 216-220:arena',135:'172-175:arena:Joey',
144:'23-30:pier 30-36:sea 36-40:hospital 40-51:blimp 51-69:deck 69-91:deck 91-95:deck 95-97:tomb 97-103:mind 103-112:tomb 119-126:virtual 126-130:ice 130-132:valley 132-136:court 136-142:field 142-147:highway 147-153:bridge 153-162:desert 162-176:park 176-190:lab 194-199:hangar 204-212:tower 212-217:deck 217-228:arena 228-231:tower 231-239:tower 239-248:tower',
145:'55-57:egypt',147:'13-18:shop 66-69:atlantis:Arthur',148:'45-50:gallery:Pegasus',
149:'27-33:office:Kaiba 107-108:town:Alister 116-136:town:Alister',152:'72-93:arena:Mai 96-98:arena:Mai',
156:'71-74:ship:Rafael 75-79:sea:Rafael 80-85:island:Rafael 85-90:sea:Rafael 91-96:city:Rafael',
159:'16-18:bridge 82-84:room',160:'168-175:stadium:Weevil',166:'70-96:town:Alister',169:'135-150:church:Valon 150-155:alley:Valon',
177:'150-162:atlantis:Dartz 162-174:ruins:Dartz 174-182:temple:Dartz 250-251:atlantis 338-339:town',
185:'81-95:office:Kaiba',187:'122-125:phone:Joey',190:'58-64:control:Kaiba 133-143:mansion:Mokuba',
192:'47-59:hospital:Grandpa 150-161:hospital:Arthur',194:'96-100:mansion:Zigfried 100-109:office:Zigfried',196:'137-139:mansion:Leon'}


routes.update({17:'camp 35:forest 44:grave 49:forest 55:grave 62:cave 69:grave 104:cave',
28:'gate 4:dining 16:hall 24:cabin 58:hall 69:gate 122:cabin',
50:'room 8:street 31:warehouse 36:street 45:warehouse 59:school 69:warehouse',
53:'school 17:yard 27:room 34:street 102:arena 121:museum',
90:'deck 3:hospital 12:deck',182:'temple 23:atlantis 44:temple 70:island 243:hospital 284:hangar',
185:'city 23:diner 53:trailer 63:park 132:street 148:dome'})
# Location name, interactive landmark and terrain family.
places={}
def group(theme,rows):
 for row in rows.split('|'):
  key,name,goal=row.split('/')
  places[key]=(theme,name,goal)
group('water',"pier/Domino Pier/Boarding pass|ship/Kingdom ferry/Deck rail|boat/Fishing boat/Fishing net|sea/Open sea/Life ring|pool/School fountain/Puzzle piece|shore/Island beach/Tide line|island/Remote island/Wreckage|aquarium/Public aquarium/Tank glass|atlantis/Atlantis/Stone tablet|swamp/Virtual swamp/Footbridge")
group('green',"forest/Kingdom woods/Trail sign|camp/Forest camp/Campfire|field/Island duel field/Duel platform|park/Kaiba Land/Park gates|valley/Spirit valley/Stone circle|yard/School grounds/School gate|zoo/Zoo/Enclosure|grave/Graveyard/Headstone|cliff/Cliff path/Lookout")
group('sand',"desert/Desert road/Tracks|egypt/Ancient Egypt/Stone tablet|temple/Temple altar/Altar|ruins/Excavation site/Carving|tomb/Pharaoh's tomb/Sealed door|town/Ruined town/Rubble")
group('dark',"cave/Cave mouth/Lantern|maze/Underground maze/Stone door|dungeon/Castle dungeon/Cell door|mind/Millennium Puzzle/Inner door|cosmos/Deep space/Starlight|lair/Dartz's sanctuary/Seal|virtual/Virtual world/Terminal|hideout/Secret hideout/Monitor|ice/Frozen lake/Ice crystal")
group('road',"street/Domino City/Crosswalk|alley/Back alley/Service door|city/City square/Street sign|phone/Phone booth/Receiver|highway/Highway/Roadblock|bridge/Bridge/Guardrail|gas/Gas station/Fuel pump|gate/Castle approach/Drawbridge|wreck/Train wreck/Torn carriage|helipad/Landing pad/Helicopter|roof/School rooftop/Rooftop stairs")
group('metal',"chopper/Helicopter/Headset|deck/Airship duel deck/Duel disk|cockpit/Cockpit/Flight console|control/Control room/Monitor|lab/Research lab/Computer|corp/KaibaCorp/Lobby desk|tower/Duel Tower summit/Duel platform|stadium/KaibaCorp Stadium/Scoreboard|dome/Kaiba Dome/Scoreboard|arena/Castle arena/Duel platform|stands/Spectator stands/Railing|jet/Aircraft/Cabin door|hangar/Hangar/Boarding ramp|engine/Engine room/Generator|rail/Train roof/Coupling|warehouse/Warehouse/Crate|lift/Tower elevator/Controls|blimp/Battle City airship/Observation window")
group('wood',"school/Domino High/Class desk|joey/Joey's room/Videotape|room/Yugi's room/Television|shop/Kame Game/Display case|cabin/Guest cabin/Bedside table|hold/Lower deck/Cabin door|church/Church/Bell rope|gallery/Art gallery/Painting|museum/Domino Museum/Exhibit|office/Executive office/Desk|mansion/Family mansion/Photograph|castle/Pegasus's castle/Portrait|hall/Grand hallway/Staircase|orphanage/Orphanage/Chessboard|dining/Dining hall/Banquet table|bar/Tavern/Counter|diner/Restaurant/Order counter|kitchen/Kitchen/Pantry|court/Courtroom/Witness stand|studioDance/Dance studio/Mirror|studio/Industrial Illusions/Sketchbook|dice/Dungeon Dice shop/Dice table|trailer/Hawkins' trailer/Research notes|train/Passenger train/Window|limo/Limousine/Car phone")
group('hospital',"hospital/Domino Hospital/Patient chart|ward/Airship infirmary/Heart monitor")
actors={'Yugi Muto':'Yugi','Yami Yugi':'Yugi','Joey Wheeler':'Joey','Tea Gardner':'Tea','Seto Kaiba':'Kaiba','Solomon Moto':'Grandpa','Mai Valentine':'Mai','Mokuba Kaiba':'Mokuba','Yami Bakura':'Bakura','Florence':'Bakura','Marik Ishtar':'Marik','Melvin':'Marik','Noah Kaiba':'Noah','Maximillion Pegasus':'Pegasus','Duke Devlin':'Duke','Zigfried von Schroeder':'Zigfried','Leon von Schroeder':'Leon','Mako Tsunami':'Mako','Weevil Underwood':'Weevil','Ishizu Ishtar':'Ishizu','Bandit Keith':'Keith','Tristan Taylor':'Tristan','Serenity Wheeler':'Serenity','Rex Raptor':'Rex','Rebecca Hawkins':'Rebecca','Ziegfried':'Zigfried'}
def key(name):return actors.get(name,name)
def board(n,d):
 a=d['scenes']
 regular={0:routes[n].split()[0]}
 for token in routes[n].split()[1:]:
  i,k=token.split(':');regular[int(i)]=k
 cuts=set(regular)|{len(a)}
 memories={}
 for token in past.get(n,'').split():
  part,k,*who=token.split(':')
  l,r=map(int,part.split('-'))
  assert l<r<=len(a),(n,l,r)
  cuts.update((l,r))
  for i in range(l,r):memories[i]=(k,who[0] if who else 'Yugi',l)
 import BuildAbridgedEpisodes as b
 source=next(b.WIKI.glob('%03d_*.wiki'%d['abridgedEpisode']))
 names={name for kind,name,t in b.parse(source) if kind=='line'}
 names-={'Giant Onscreen Text','Onscreen Text','Caption' ,'Captions','Narration','Narrator','Text','Voice','Domino City','Computer','Digital Voice'}
 # Some speaker tags were flattened into narration during the original import.
 overrides={}
 skip=[]
 credits=False
 for i,line in enumerate(a):
  if line['type']!='talk':continue
  text=line['text']
  if re.match(r'(?i)^special thanks (to|$)',text):credits=True
  if re.search(r'(?i)stinger|post[- ]ending',text):credits=False
  if credits or re.fullmatch(r'(?i)(?:\d+x\d+|stinger:|post-ending|flashback starts|back to present day\.?)',text):
   skip.append(i);continue
  if line.get('speaker') in names:continue
  tag=re.match(r"^([A-Z][A-Z '.-]{1,42})(?: \(([^)]+)\))?:\s*(.+)",text)
  if tag and tag[1] not in ('NOTE','TITLE','EPISODE','TEXT','SUBTITLE','CAPTION'):
   name=b.speaker_name(tag[1].strip())
   if n<41 and 'Hawkins' in name:continue
   names.add(name)
   overrides[i]=dict(speaker=name,text=('('+tag[2]+') ' if tag[2] else '')+tag[3])
 stages=[]
 last=None
 for i in sorted(cuts)[:-1]:
  setting=regular[max(x for x in regular if x<=i)]
  place,hero,flash=memories.get(i,(setting,'Yugi',-1))
  if last==(place,hero,flash):continue
  last=place,hero,flash
  theme,title,goal=places[place]
  stages.append(dict(at=i,place=place,theme=theme,title=title,goal=goal,hero=hero,flash=flash>=0))
 for j,s in enumerate(stages):
  l=s['at'];r=stages[j+1]['at'] if j+1<len(stages) else len(a)
  lines=[(i,overrides.get(i,a[i]).get('speaker')) for i in range(l,r)
         if a[i]['type']=='talk' and i not in skip and overrides.get(i,a[i]).get('speaker') in names]
  if s['flash'] and s['hero']=='Yugi' and lines and not any(key(x)=='Yugi' for _,x in lines):
   s['hero']=key(lines[0][1])
  if n==3 and l==6:s['hero']='Joey'
  if n==3 and l==66:s['hero']='Mai'
  if n==3 and l==75:s['hero']='Yugi'
  cast=Counter(name for i,name in lines if key(name)!=s['hero'])
  s['cast']={}
  for name,count in cast.most_common():
   if key(name) not in s['cast'].values():s['cast'][name]=key(name)
   if len(s['cast'])>=7:break
  # Approach the first speaker and change focus at later conversation turns.
  s['tasks']={}
  last=l-17;prev=None
  for i,name in lines:
   if name in s['cast'] and i-last>=17 and name!=prev:
    s['tasks'][l if prev is None and i-l<5 else i]=name
    last=i;prev=name
  if s['flash'] or not s['tasks'] or min(s['tasks'])>l:
   s['tasks'][l]=s['goal']
  if n==3 and l==75:s['cast'].pop('Tristan Taylor',None)
  if n==3 and l==6:s['cast'].pop('Serenity Wheeler',None) # on tape
  if n==3 and l==70:s['tasks']={70:'Weevil Underwood'} if 'Weevil Underwood' in s['cast'] else {70:'Deck rail'}
  if n==3 and l==75:s['tasks']={77:'Life ring',78:'Joey Wheeler'}
  if n==3 and l==6:s['tasks']={6:'Videotape'}
  if n==3 and l==22:s['tasks']={22:'Joey Wheeler'} if 'Joey Wheeler' in s['cast'] else {22:'Class desk'}
  if n==3 and l==37:s['tasks']={37:'Puzzle piece'}
  assert all(v in s['cast'] or v==s['goal'] for v in s['tasks'].values())
 return dict(count=len(a),skip=skip,overrides=overrides,speakers={k:key(k) for k in sorted(names)},stages=stages)
def main():
 result={}
 for n in routes:
  d=json.loads((ROOT/f'Scripts/1_{n}.json').read_text(encoding='utf8'))
  result[n]=board(n,d)
 p=ROOT/'Blocking.json'
 p.write_text(json.dumps(result,indent=1,ensure_ascii=True),encoding='utf8')
 meta=p.with_suffix('.json.meta')
 if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nTextScriptImporter:\n  externalObjects: {}\n')
 stages=[s for b in result.values() for s in b['stages']]
 print(len(result),'episodes',len(stages),'scenes',len({s['place'] for s in stages}),'places',sum(s['flash'] for s in stages),'flashback scenes',sum(len(s['tasks']) for s in stages),'tasks')
if __name__=='__main__':main()

