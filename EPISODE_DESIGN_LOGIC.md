# Episode design logic

## Give this instruction to the next writer

> Read this guide, the previous episode's ending and the supplied episode brief. Implement one episode. List the locations, characters, matchups, results and reveals in broadcast order before editing. Identify the playable side and progression rule for every duel. Keep the user's dialogue and timing. Write short original connective lines only where needed. Deliver the playable episode, matching source and runtime data, continuity notes and test results. Flag missing facts instead of quietly choosing a winner or importing a later reveal.

The player lives through one protagonist's story. Within a machine, nobody knows about the simulation. Keep the outer cast, investigation, signatures, collectibles, machine lore and hints out of dialogue, scenery, objectives, portraits and duel UI. System messages such as Memory Duel unlocked belong in the interface. The outside story reads machine completion separately.

## How to build an episode

1. Write the opening situation in one sentence. Start on the first meaningful action. In Episode 2, Joey is staring at a hand he could never play.
2. Give each location a purpose. Use a walk when the player can pursue a goal, such as finding Solomon for help. Use a cut for elapsed time or moving upstairs. Make sure the destination exists and players can reach the named NPC.
3. Give each scene a consequence. Joey's loss exposes his deck problem. His question takes the group to the shop. The package raises a question that the tape answers. Avoid generic greetings, invented challengers and filler errands.
4. Let characters react differently. Yugi looks for a solution. Joey tries to avoid the work. Solomon answers him dryly. Give the joke its own dialogue box when timing matters. Leave room for fear or silence before the closing gag.
5. Track who is present, who enters, what each person knows, where each prop is and who holds it. A package arriving and its contents being revealed are separate events. A voice from off-screen need not have a map sprite.
6. End on the specified final line or image. Award episode completion once after the aftermath. Do not convert a cliffhanger into a generic victory speech.

## Duel decision table

| Situation | Player experience | Progress |
|---|---|---|
| Lead participates, including a transformed lead or team | Play the lead's side. Put that side first even when the source lists it second. | Default requires a win. Retry losses. |
| Lead participates and both outcomes lead to the same scene | Still play the duel. Set `advanceOnLoss` true. | Win and loss enter one shared aftermath. Withdrawal or launch failure stays at the duel. |
| Neither side includes the lead | Show the decisive moment or report it. Reveal a memory right there. | No deck choice, battle or victory requirement in the story. |
| No duel | Use dialogue, exploration and consequences. | Finish after the last beat. Never manufacture a duel. |
| Duel spans episodes or has no clear winner | Track the start and resolution separately. | Avoid duplicate replays. Confirm the intended playable side before assigning a winner. |

The eight leads in machine order are Yugi, Jaden, Yusei, Yuma, Yuya, Yusaku, Yuga and Yudias. Yami Yugi and the Pharaoh count as Yugi. Yami Bakura does not. Use the lead's recognized name in the player field when an alias is ambiguous.

### Memory Duels

- Inside a machine, press Esc and choose Memory Duels. The list contains the current machine's revealed matchups, including earlier episodes. A completed episode also exposes its entries for older saves.
- Put the canonical winner first. The first replay uses that character's deck against the loser's deck. Do not offer the personal deck. Victory unlocks Reverse for that exact machine, episode and match ID. Reverse swaps both identities and both decks.
- Loss and withdrawal leave the first side available. A reverse victory never changes the story. Replaying grants no campaign rewards, episode clears or outside progress. Return to the paused scene.
- Keep IDs stable. Two meetings between the same people need distinct keys. Flags use `memory.<machine>.<episode>.<id>.seen` and `.won`. Never use a character-wide win flag.

## Worked examples and continuity

### Machine 1, Episode 1 — The Heart of the Cards

| Location | Required sequence | Game rule |
|---|---|---|
| Classroom | Yugi duels Joey. Kaiba overhears the rare card conversation. | Play Yugi against Joey. |
| Shop | Yugi, Joey, Tristan and Tea see Solomon Moto's Blue-Eyes White Dragon. Kaiba demands it. Solomon refuses because of its sentimental value. Kaiba storms out. Joey delivers the Kaibah joke and Tristan answers “Big time!” | Keep the friend's identity and the circumstances of the gift secret. |
| Night | Kaiba calls. He kidnapped and defeated Solomon and orders Yugi to pick him up. | Reveal Kaiba vs. Solomon as a memory after the call. |
| KaibaCorp | Solomon lies on the floor and hands Yugi his deck. Kaiba tears the card. Yugi defeats Kaiba and uses the Puzzle against his evil side. | Play Yugi against Kaiba. Require victory. |
| Hospital | Solomon wets himself. | Finish the episode here. |

**Continuity lock** — Use Solomon Moto and Yugi Muto. No Rebecca Hawkins appearance, name, cameo or preview in Episodes 1–40. She debuts in 41. In 42, Dr. Hawkins explains that he gave Solomon the card in Egypt. Preserve the emotional reason for refusing Kaiba long before explaining the history.

### Machine 1, Episode 2 — The Gauntlet Is Thrown

| Order | What the player sees | Trigger |
|---|---|---|
| 1 | Tea beats Joey in class. Joey asks Yugi how to fix his deck. | Immediately unlock Tea vs. Joey. Win as Tea to play as Joey. |
| 2 | Walk to the shop. Solomon offers hours of training. Joey asks for a montage. | “Who do you think you are, Rocky Balboa?” |
| 3 | Upstairs with Yugi, Tea and Joey, Industrial Illusions delivers a package. Joey contrasts the duel headlines with kidnapping and elder abuse. | Keep the package closed. |
| 4 | Rex loses the televised regional final. Pegasus awards Weevil the trophy and immediately overshadows it with a bigger tournament. | Unlock Weevil vs. Rex at the result, before the trophy speech. |
| 5 | Yugi opens the package. The glove, Star Chips and videotape are inside. Pegasus explains the tournament on tape. Time stops. Yugi becomes Yami. | Only now offer the story duel. |
| 6 | Yami duels Pegasus through the TV. Pegasus admits he did not invent the game and takes Solomon's soul. | Both completed outcomes enter the same scene. |
| 7 | Yugi rushes to the TV and cries “Nooo, Grandpa!” Joey and Tristan answer “Hey, Yugi, down in front! We're trying to watch that!” | End here. Grandpa's soul remains captive. |

## Implementation recipe

Paths are relative to the repository. Use one-based machine and episode numbers in files. Simulation uses zero-based indexes internally.

1. Edit `RPGMaker/DuelWorld/data/EpisodeScripts/M_E.json` and mirror it in `Assets/Resources/Series/Scripts/M_E.json`. Preserve the header fields. Protect authored episodes in `BuildEpisodeScripts.py` before regenerating. The generic five-scene template is replaced at runtime. Episode 1 uses custom beats in `YugiWorldScreen.cs`. Follow `1_2.json` and `SeriesWorldScreen.cs` for subsequent episodes.
2. Keep `Assets/Resources/Series/Matches.txt` in episode order for Machine 1. For another machine use `Matches2.txt` through `Matches8.txt` and explicit authored memory scenes. Five fields describe story rows. A sixth field identifies a memory. The opponent deck comes BEFORE the player's deck. Preset keys come from `Assets/Resources/Crown/Rivals.txt`. Never display internal deck keys as names. Later placeholder matchups, sides and decks need verification against the brief.
3. Reference memory IDs exactly once at the appropriate result. Authored scripts explicitly provide their own story duel scenes. The Machine 1 fallback constructs scenes from the catalog only for template episodes.
4. Check map IDs and NPC names in `Assets/Resources/Series/Maps`. A travel scene loads the spawn. A walk scene requires a reachable adjacent tile. Restore an accessible map before leaving a closed set. Include new map IDs in the index and preserve existing Unity metadata.
5. Scene indexes persist. When replacing an existing episode, deliberately migrate or restart its unfinished checkpoint. Preserve completed episodes and existing memory keys.

The following catalog lines correspond to Episode 2.

```text
2|Tea|Joey Wheeler|academy|gia|class
2|Weevil Underwood|Rex Raptor|academy|mechanic|regional
2|Yugi|Maximillion Pegasus|host|king
```

This shortened example shows the supported scene types. Read the full episode for pacing.

```json
[
  {"type":"travel","map":"yugi_classroom"},
  {"type":"memory","memoryId":"class","text":"Tea wins the classroom duel."},
  {"type":"talk","speaker":"Joey","text":"Yug, how do I fix this deck?"},
  {"type":"walk","map":"yugi_shop","to":"Solomon Moto"},
  {"type":"travel","map":"yugi_room"},
  {"type":"memory","memoryId":"regional","text":"Weevil wins the regional final."},
  {"type":"duel","speaker":"Yami Yugi","opponent":"Maximillion Pegasus","deck":"king","rivalPreset":"host","advanceOnLoss":true,"shadow":true},
  {"type":"talk","speaker":"Maximillion Pegasus","text":"I didn't invent this game."},
  {"type":"travel","map":"yugi_classroom"}
]
```

## Copy for each new brief

- Machine, episode, title and lead —
- Opening location, previous consequence and characters present —
- Ordered locations, objectives, entrances and exits —
- Each duel, participants, result, player side, deck pair and unlock moment —
- Required lines, joke timing, emotional turn and final image —
- Reveals allowed now, secrets to keep and state carried forward —
- Missing information or placeholder assets —

## Acceptance checks

- Compare source and runtime JSON. Check each walk route, map spawn, deck key and unique memory ID. Search for forbidden early reveals.
- Play from the previous ending. Pause before and after each result. Lose, withdraw, win, reverse, save and reload. Check that another matchup stays locked until its own win.
- Test the story duel with both deck choices. Check win, loss and withdrawal independently. Verify the last line, the next episode's starting location and a single award.
- Run SimulationTests and YugiWorldTests. Report compilation, standalone tests and actual Unity playtesting separately.

## Staging imported Machine 1 episodes

Keep user scripts intact. The separate staging track lives in Assets/Resources/Series/Blocking.json. Regenerate it from the repository root with `python -B StageMachineOne.py` after updating routes or dialogue. A route starts with the first set and lists later source indexes and places. Count from zero, including original travel, memory and duel entries. Each past interval includes its start and excludes its end. Give interrupted memories separate intervals. Provide a viewpoint after the place when a character experienced the event.

For example, Episode 3 uses `90-93:park:Joey` to let the player walk through Joey's memory with Serenity. On return to the same location the runtime restores the prior position when free. An ordinary location change has an exit on the right. Use E beside the highlighted character or prop. In the sea sequence, grab the life ring and reach Joey. Verify the saved map, viewpoint and story index after leaving mid-flashback.

EpisodeStage.cs constructs sets at runtime. SeriesWorldScreen.StageEpisode preserves the imported duel order and replaces old travel instructions. Custom props and sprites use the Domino sheet, fan-art rows and code-drawn pixel art. Check location assignments, speaker aliases, flashback boundaries and inferred conversational stops by hand after script edits. A changed scene count disables that episode's track until regenerated. Equal-length edits still require review. Test new and migrated saves in Unity.

## Synopsis adaptation

Use [LK_STANDARD.md](LK_STANDARD.md) for the writing matrix, voice rules, worked example and 86 close readings. Use [LK_Explorer.html](Docs/LK_Explorer.html) to inspect the evidence and prepare a beat sheet.
