# Duel World — Story Design Document

> This is my understanding of what you told me, written back to you so you can check it.
> If anything here is wrong, it is my understanding, not your instruction — tell me and I'll fix the document
> and the game to match.

---

## 1. The one-sentence version

You play as **Nico**, who is invited to **Duel World**, a virtual-reality theme park where you can
play duels from the past. The park has **8 machines**. Entering a machine does not show you a menu —
it **puts you inside that anime's protagonist**, and you live their life as a **fully playable RPG**.
Each clear brings Nico back to a real-world opponent. Eight wins outside the machines open the Meridian Open.

## 2. How you communicated it to me (your walkthrough)

You did not give me a feature list. You walked me through the game as if we were playing it:

1. **New Game.** You are Nico.
2. Nico **gets a letter**. It invites him to Duel World.
3. **Nico's family comments** on it. **Nico comments back.** **Nico is excited.** He goes to Duel World.
4. At Duel World **all there is** is **a shop and 8 machines** that you interact with to play each
   character's story.
5. You interact with the **season 1 machine**. You are **no longer Nico**. You are **Yugi**.
6. You **walk around as Yugi** in a virtual world. The machine has put you inside his life.
7. **Episode one happens to you**, not from a menu: you are **in class**, **Joey wants to duel you**,
   **Kaiba overhears that your grandpa has a card shop**, and after school you **walk there** — as Yugi.
8. This is not "select episode 1, duel, select episode 2, duel". Your exact words:
   **"I'm talking about 8 full RPG's in one RPG."**
9. While inside a machine you can **open the menu and leave at any time** — then you are Nico again.
10. In a duel you choose **the story deck** the character used in that duel, or **Nico's own deck**,
    built from cards bought with **currency earned from winning**, spent at the **shop in the park**.
11. **After eight machine clears and eight outside wins**, Nico enters the rooftop tournament. Dr. Sorn is the final opponent.

Two analogies you used to pin down the feeling:
- **Desmond → Altair → Ezio in Assassin's Creed**: the machine makes you *be* the other person.
- **Willy Wonka meets Assassin's Creed**: the strange wonder of the park plus the sensation of
  living someone else's memories from the inside.

## 3. The core mechanic (the part I got wrong)

The machine is an **identity swap into a playable world**, not a level-select screen.

- **Wrong (what I built first):** a list of 1,215 "Episode N — Opponent" rows; click one, get a duel.
- **Right (what you want):** you are standing in Yugi's school as Yugi. You walk over to Joey.
  He challenges you. That conversation *becomes* the duel. Then you walk past Kaiba, hear him
  talk about your grandpa's shop, and after school you walk to the shop yourself. The episode is
  something you **live through**, not something you select.

So an "episode" in this design is a **sequence of places, people, conversations and duels**, not
one duel entry in a list.

## 4. The player's arc

### 4.1 Nico, before the park
New Game puts you in Nico's shoes. The inciting event is a **letter**. His family reacts to it,
Nico replies, and he is excited to go. That is the emotional starting point — Nico is a person with
a family, not just a menu cursor.

### 4.2 The hub: Duel World
The park itself is deliberately small: **a shop and 8 machines**. Nothing else. The shop is where
duel earnings become cards for Nico's own deck. The 8 machines are the doors into the 8 games.

### 4.3 Inside a machine
- You **become** the protagonist — the machine does not let you watch from outside.
- You have a **body in that world**: you walk around, approach characters, and trigger scenes.
- The anime's story unfolds by **being there** for it. Episode 1 is your first afternoon.
- Duels come out of the story. Each duel lets you use either:
  - **Story deck** — the deck that character is using in that duel in the show, or
  - **My deck** — Nico's saved deck, funded by duel currency and the park shop.
- **Esc / menu → leave machine** at any time. You return to Nico in the hub, and your progress in
  that world is not thrown away.

### Story boundaries for all eight machines

Inside a machine the protagonist lives solely in the world of that series. Keep dialogue, narration, props, collectibles, objectives, portraits and menus free of the outside cast, their memories and their plot. Machine 1 uses Solomon Moto for Grandpa. Shared card mechanics and saved progress carry no story information into a machine.

The outside campaign reads machine completion flags to advance its own chapters. Keep all clues about the family, surveillance and tournament in the outside campaign. Avoid retelling the anime in outside chapters.

### 4.4 Nico between visits

Each machine has one permanent clear. Nico can finish the machines in any order. The number of different machines finished determines which chapter comes due. After a clear, Nico investigates the marked object, speaks to his opponent and duels with his own deck. He can shop, edit his deck and retry before returning to the park.

1. Gia gets the game Nico promised her. An unplugged guest pass prints the score.
2. Luca takes Nico to an address the city demolished years ago.
3. Mara, the director's daughter, finds photographs taken from the height of Nico as a child.
4. Marco traces the radio signal to the white streak in Nico's hair. The eight worlds have been scanning him while he plays.
5. Bianca gives him the chance to go home. He chooses to stay because someone else will get the next letter.
6. Denise discovers the shipping cases and seven empty coordinates. Gia volunteers to help Mara.
7. Elena finds the recording Sorn offered Gia.
8. Pietro guards the qualifying table at Meridian Tower, the city's tallest building.

### 4.5 The Meridian Open

In the quarterfinal Gia reveals she traded Nico's private notebook for a recording of her brother. Keep the hurt unresolved through the tournament. In the semifinal, use the folded bus ticket, the two cuts and one tap, and the mended ring. Never give Nico a line explaining the Ferryman's identity. No unmasking, family photograph reveal or explanatory credits.

The rooftop broadcast needs the emotional peak of the final to power a radar pulse through Nico. Seven replies would give Sorn the exact coordinates of the Millennium Items. Mara sacrifices herself at the bypass. The duel against Sorn decides whether he can fire the reserve. A rematch resumes after Mara's scene. At home, Gia knocks. Nico moves a chair. Nobody announces that they are friends again.

## 5. The eight machines

| Machine | Series | Who you become |
|---|---|---|
| 1 | Yu-Gi-Oh! | Yugi Muto |
| 2 | Yu-Gi-Oh! GX | Jaden Yuki |
| 3 | Yu-Gi-Oh! 5D's | Yusei Fudo |
| 4 | Yu-Gi-Oh! ZEXAL | Yuma Tsukumo |
| 5 | Yu-Gi-Oh! ARC-V | Yuya Sakaki |
| 6 | Yu-Gi-Oh! VRAINS | Yusaku Fujiki |
| 7 | Yu-Gi-Oh! SEVENS | Yuga Ohdo |
| 8 | Yu-Gi-Oh! GO RUSH!! | Yudias Velgear |

Each machine is its own **complete RPG world**, with its own maps, characters and story — eight
games living inside one game.

## 6. Rules we agreed in conversation

- We **override the project's "original content only" rule** and use the real anime characters,
  series and episodes. This is logged as a decision in `CONTEXT_LOG.MD`.
- **All episodes playable.** But "playable" now means *lived as RPG scenes*, not rows in a list.
- **Story decks are approximated** with the codex presets I already have, unless you supply real
  deck lists.
- Each of the 8 machines gets a **full walkable RPG**, not a duel selector.
- Sorn stays **locked until all 8 are finished**.

## 7. Implementation status (2026-12-21)

- New Game opens at the bakery with Nico, Bianca, Gia and Luca. The letter and dialogue are a first draft using the existing family cast.
- Nico walks through a single park with a card shop and eight machine stations. The initial layout uses the existing park backdrop. Duel wins earn DP for the shop.
- Machine 1 opens the existing walkable first afternoon. Leaving preserves the map, position and story flags.
- Machine 1 has five maps. Machines 2-8 each have three connected maps. Machines 3-8 have provisional layouts and stand-in actors. Many scenes still reuse an objective and a duel. Full episode-specific RPG writing remains in progress.
- The outside chapters, tournament and epilogue use Crown/Outside.txt. All evidence is found outside the machines.
- Duel Harbour is reserved for future versus multiplayer.

### Production pipeline added after the first playable slice
- The installed authoring tool is **RPG Maker MZ** (you called it MV). `BuildRpgMakerProject.py` writes a real MZ project under `RPGMaker/DuelWorld` with 48px tilesets, 4×2 character spritesheets and MZ map JSON; `ExportFromRpgMaker.py` imports those into Unity as `Assets/Resources/Series/Art` and `Assets/Resources/Series/Maps`. `RpgMakerMap.cs` renders the MZ tiles and sprites in the machine worlds.
- `FetchEpisodeSources.py` retrieves **episode titles** from Wikipedia (facts only, CC BY-SA; attribution in `Docs/EpisodeSources/ATTRIBUTION.txt`). Full copyrighted episode transcripts are not downloaded. `BuildEpisodeScripts.py` then writes **one original RPG event script per episode** — 1,215 scripts, exported into `Assets/Resources/Series/Scripts/`. Each script is a talk / walk / duel scene sequence built from the title, so it can drive an episode's RPG scenes once each series world is authored.

- Machine 2 now runs on the same principle as machine 1: `SeriesWorldScreen.cs` reads the exported maps and the per-episode event script, walks you through Duel Academy as **Jaden Yuki**, and plays talk / walk / duel scenes in order. Its world is the campus → arena → dormitory, with Alexis, Chazz, Zane, Bastion and Syrus as the first characters. Episode 1 is "The Next King of Games".

### Episode 1 continuity

Yugi duels Joey in class. Kaiba overhears the rare-card conversation. Joey, Tristan and Tea accompany Yugi to Solomon Moto's shop. Solomon refuses to sell the Blue-Eyes because a friend gave it to him. The night call establishes the kidnapping and Solomon's off-screen defeat. Yugi receives his deck and faces Kaiba at KaibaCorp. The Puzzle judgment leads to the hospital scene. Completion is recorded after the last hospital line.

Keep Rebecca entirely absent through Episode 40. She makes her first appearance in Episode 41. Dr. Hawkins confirms his gift to Solomon in Egypt in Episode 42. The paper envelope is the visual link. Episodes 1, 41 and 42 use the authored RPG Maker scripts preserved by BuildEpisodeScripts.py.

## 8. Remaining work and sources

Machine 1 uses the broadcast numbering. The first school and shop scenes are in YugiWorldScreen. Series/Matches.txt orders the later fights. Series/Interludes.txt provides original short scenes. The legacy JSON exports supply titles and trigger the runtime replacements for placeholder content. Custom scene arrays bypass these replacements.

The table is a draft. It includes condensed simulations of flashbacks, team battles and a dice match. Multi-episode fights generally play once. Most matches require a win, even where the original outcome differs. Audit minor matches, off-screen tournament pairings, exact decks, outcomes and formats before tagging as complete. The dialogue is original. No abridged transcript is bundled.

Use the individual Yugipedia episode pages (https://yugipedia.com/wiki/Yu-Gi-Oh%21_-_Episode_001 through Episode_224), and the five broadcast season guides (https://en.wikipedia.org/wiki/Yu-Gi-Oh!_Duel_Monsters_season_1 through season_5) as factual references. Abridged series numbering differs (https://thetvdb.com/series/yu-gi-oh-the-abridged-series).

Machines 2-8 still need verified match sequences, unique episode scenes and additional maps. Current challenge names come from the old generated scripts. They repeat. Check deck compatibility and native opponent behavior, which depends on the installed deck files. Playtest transitions, saving, the outside clues, retries and tower ending in Unity.


## Episode authoring and Memory Duels

Follow [EPISODE_DESIGN_LOGIC.md](EPISODE_DESIGN_LOGIC.md) for the first two episodes and future scripts. Play story duels as the lead. Inside a machine, open Esc and choose Memory Duels after a side match resolves. A win unlocks the other side of that matchup. Episode 2 continues after either completed Pegasus result.
