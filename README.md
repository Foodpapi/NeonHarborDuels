# Neon Harbor Duels

**See `STORY_DESIGN.md` for the agreed plot and gameplay vision** — especially the "8 full RPGs in one RPG" machine design and what is still to build.

Open Assets/Scenes/Main.unity in Unity 2022.3.55f1 and press Play. Choose New Game, Load Game or Options. New Game opens at the Bellandi bakery. Press E, Space, Enter or click Next to read the invitation and talk with Nico's family. The opening saves after each line. Older saves start here with existing cards and progress intact.

## Duel World machines

Walk with WASD or arrows, or click a destination. Approach a machine or the shop and press E. Clicking a station walks Nico over, then clicking again interacts. F8 opens the deck editor. Esc opens the pause menu with Save and return to title.

Machine 1 has five maps, including KaibaCorp and the hospital. Each other machine has three. Each world follows its own series. Outside investigations only appear after returning to Nico. Esc opens the menu and Leave machine returns you to Nico. Each machine remembers its own progress.

After a clear, investigate the marked object and meet the opponent in the real world. You can edit your deck, shop and retry. Win eight outside duels to qualify for the Meridian Open. The ending takes place back at the bakery.

Machine 1 has original parody dialogue and a provisional broadcast-order match list. Team and special-format games use two-sided approximations. Machines 2-8 reuse encounter templates, and machines 3-8 use stand-in art. See STORY_DESIGN.md for the current content limits and references.

### RPG Maker MZ pipeline

The machine-1 world uses the project's RPG Maker MZ install (`C:\Users\Peter Allegro\Downloads\RPG.Maker.MZ.v2025.11.30\game` — you called it MV, but the installed version is MZ). `BuildRpgMakerProject.py` generates an MZ project under `RPGMaker/DuelWorld` with an original 48px pixel-art tileset (wood school floors, desks/chairs, chalkboard/windows, street asphalt/sidewalk/crosswalk, storefronts, bookshelves and shop counter), 4×2 character spritesheets with recognizable hair and outfit silhouettes for the Yugi/GX anime cast, and MZ map JSON. Those tiles are placed throughout the classroom, Domino City street and Grandpa's shop. `ExportFromRpgMaker.py` copies the PNGs into `Assets/Resources/Series/Art/` and converts the maps into `Assets/Resources/Series/Maps/*.json`, which `RpgMakerMap.cs` loads and paints at runtime. Re-run both scripts after changing the RPG Maker project.

**Machine 2 is now a walkable world too:** `SeriesWorldScreen.cs` is a generic, script-driven RPG engine. Enter machine 2 from the park and you are **Jaden Yuki** in Duel Academy, walking the campus, arena and dormitory. Episode scripts (talk → walk → duel scenes) drive the story; duels offer the story deck or your own deck. The RPG Maker project now includes Jaden, Alexis, Chazz, Zane, Bastion and Syrus sprites plus the GX maps.

`FetchEpisodeSources.py` pulls episode titles from Wikipedia (facts only, CC BY-SA — see `Docs/EpisodeSources/ATTRIBUTION.txt`). `BuildEpisodeScripts.py` then crafts **one RPG event script per episode** (1,215 files) in `RPGMaker/DuelWorld/data/EpisodeScripts/`, exported to `Assets/Resources/Series/Scripts/`. Episode 1 of machine 1 remains the hand-authored scene in `YugiWorldScreen.cs` (classroom → Joey → Kaiba → walk to Grandpa's shop).

**LK standard (machine 1, episodes 3+):** `FetchAbridgedSources.py` caches the Yu-Gi-Oh Abridged season listings and transcripts from the ygotas wiki (CC-BY-SA), and `BuildAbridgedEpisodes.py` turns each transcript into its anime episode's script, keeping the dialogue and order, mapping scene locations to maps, and placing the cataloged duels where the episode mentions them. Machine episodes use the anime numbering, so a transcript is anchored at the first anime episode it parodies. Episodes 1, 2, 41 and 42 stay hand-authored. Episodes with no Abridged source keep the generated template.

## Legacy project notes

# Neon Harbor Duels

A neon-drenched harbor card duel, built as a clean **Unity 2022.3.55f1 LTS** project.

## Requirements

- Unity Editor **2022.3.55f1** (LTS) — the version is pinned in
  `ProjectSettings/ProjectVersion.txt`.
- No external assets or services are required. The built-in render pipeline is used and
  every UI element is generated in code, so the project runs with an empty asset folder.

## Run the game

1. Open the repository root as a Unity project (Unity Hub → Add → select this folder).
2. Wait for the package resolver to finish (packages come from `Packages/manifest.json`).
3. Open `Assets/Scenes/Main.unity`.
4. Press **Play**.

The scene contains a single `GameBootstrapper` GameObject. On play it:

- creates the camera, light, canvas, and event system if they are missing;
- builds the card database (10 starter cards);
- builds the main menu and waits for input.

### F8 binder and debug scene

Use F8 in Crown, including the opening message. Click any pocket to inspect a card. Scroll over the binder or use Page Up / Page Down to turn spreads. Search works across all pages. Owned means saved copies. Playable includes supported loan cards. D on a pocket is the draft count, × is the owned count. The collection and deck are separate.

Open Assets/Scenes/MainDebug.unity for Grant +1 and Grant +3. Both permanently add to the shared save, even when you cancel the deck draft. Add to deck grants missing copies in debug. Save deck applies the normal copy and size limits. Catalogue-only cards may be collected but cannot be played without engine support. Main.unity has no grant controls.

Debug removal: remove the debug scene, Debug folder, BinderTests, and the DEBUG access hooks in LocalLibrary. Keep the regular ownership and deck validation checks.

Debug also lets you load any `.ydk` in Assets/Decks as your deck: cycle the picker at the bottom of the F8 binder (or on the main menu in place of the footer). The selection replaces your deck for the next real-rules ocgcore duel.

The game opens in Providence. Last Crossing is accessible from the pause menu.

### Harbor overworld

Press **Play** and you are standing in **Ferry Landing**, a rain-lit port district drawn top-down.
Everything is generated in code — no tilemap, sprite or scene assets are required.

- Two authored districts, **Ferry Landing** and **Cranes Row**, connected by the east road.
- Smooth tile movement (WASD / arrow keys) with collision, a camera that follows the player, and a
  fade when you cross a district border.
- Three NPCs with dialogue: **Ines** (stall vendor — shop and duel), **Old Ferryman** (lore, and a
  card if you ask) and **Dockhand Ro** (Cranes Row — duel). Choices are clicked or picked with
  **1-4**; **E** advances.
- The stall reuses `ShopService` and the Sacred codex, so cards you buy are the cards you duel with.
- **Esc** opens the pause menu (resume, save, collection, main menu, quit). The player's district
  and tile are persisted in `SaveData`, so quitting and reloading drops you back where you were.

| File | Purpose |
| --- | --- |
| `Assets/Scripts/Overworld/HarborMap.cs` | Tile types, ASCII-authored districts, NPCs, exits, persisted position. |
| `Assets/Scripts/Overworld/MapArt.cs` | Paints a district into a texture (water, sand, grass, stone, planks, roofs, props). |
| `Assets/Scripts/Overworld/OverworldScreen.cs` | The overworld screen: viewport, camera, movement, dialogue, shop, pause menu. |
| `Assets/StreamingAssets/Dialogue/old_ferryman.json` | Old Ferryman dialogue. |
| `Assets/StreamingAssets/Dialogue/cranes_ro.json` | Dockhand Ro dialogue. |

#### Art

All art is **original and generated from code** — the project ships no third-party or ripped
assets. `Assets/Resources/Sprites/` holds the PNGs, loaded at runtime by
`Assets/Scripts/UI/SpriteLibrary.cs` (`Resources.Load` with a cache; if art is missing the UI
falls back to flat colour).

| Folder | Contents |
| --- | --- |
| `Portraits/` | Six 192×192 busts: `ines`, `ro`, `sable`, `voss`, `ferryman`, `player`. |
| `Cards/` | Forty 128×128 card arts, one per Sacred card id (`card_<id>.png`). |
| `Duel/field.png` | 1600×900 harbor-dusk backdrop for the duel screen. |

The art appears on the duel field and both duelists, in the card hand, beside each dialogue
speaker, and next to every opponent in the RPG roster. Keep the file names and `SpriteLibrary`
picks up replacements automatically.

### Main menu

The game now opens on the main menu (in both `Main.unity` and `MainDebug.unity`), so you always
choose how to start instead of resuming invisibly.

| Button | Action |
| --- | --- |
| **Continue · Load Game** | Resumes the Crown campaign at the last saved checkpoint (greyed out when no save exists). |
| **New Game** | Erases progress (the old save is kept as `save.json.bak`) and restarts the Crown campaign. Needs a second click to confirm. |
| **Duel with Starter Deck: Pegasus** | A real-rules `ocgcore` duel against WindBot using the 50-card Starter Deck: Pegasus preset. |
| **Enter the Harbor** | Opens the top-down harbor overworld. |
| **Sacred Duel (Modern Rules)** | Starts a Sacred Cards duel with Master Rule 5 mechanics against the AI. |
| **Sacred RPG** | Opens the Sacred progression hub (roster, shop, deck editor). |
| **Collection** | Shows every card in the database. |
| **Quit** | Stops play mode (editor) or quits the build. |

### Duel

- Click a card in your hand to play it (costs mana, deals its attack to the opponent).
- **End Turn** passes to the opponent, who deals damage, then starts your next turn with
  one more maximum mana.
- Reduce the Harbor Warden to 0 HP to win.

### Sacred Cards duel (modern rules)

The **Sacred Duel** button launches a self-contained recreation of *Yu-Gi-Oh! The Sacred Cards*
using modern **Master Rule 5** mechanics. It does not depend on the EDOPro/ocgcore bindings in
`Assets/Scripts/Duel/` (those need a native `libocgcore` and a `cards.cdb`, which are not shipped);
it runs on a hand-written C# engine plus a JSON card codex.

Implemented rules:

- 8000 LP, 6-card opening hand (the first turn does not draw), one draw per turn after that,
  40–60 card main deck, 4-card extra deck.
- 5 monster zones and 5 spell/trap zones per player, plus 2 pendulum scales.
- Draw → Standby → Main 1 → Battle → Main 2 → End phase flow.
- One normal summon/set per turn, tributes for level 5+ and level 7+ monsters.
- Special summons: ritual (with ritual spell), fusion, synchro (Tuner + level total), Xyz (materials of equal level).
- Normal, quick-play, continuous, equip, field and ritual spells; normal, continuous and counter traps.
- Spell-speed chains with a response prompt, negation, and trap triggers on attack/destruction.
- Battle with attack/defense positions, flip summons, piercing damage, and direct attacks.
- Greedy AI opponent that activates spells, summons, extra-deck summons, attacks and responds to chains.

| File | Purpose |
| --- | --- |
| `Assets/StreamingAssets/Sacred/cards.json` | 40-card codex (monsters, spells, traps, effects). |
| `Assets/Scripts/Sacred/CardCodex.cs` | Card types, effect schema, JSON loader. |
| `Assets/Scripts/Sacred/DuelEngine.cs` | Master Rule 5 engine: zones, turns, summons, chains, battle. |
| `Assets/Scripts/Sacred/DuelAi.cs` | Greedy AI that plans and steps through its turn. |
| `Assets/Scripts/Sacred/SacredDecks.cs` | Player and AI deck lists. |
| `Assets/Scripts/Sacred/SacredDuelScreen.cs` | Playable duel screen (zones, hand, log, prompts). |
| `Assets/Scripts/Sacred/SacredRpg.cs` | RPG mode data: opponents, shop, deck builder, rewards. |
| `Assets/Scripts/Sacred/SacredRpgScreen.cs` | RPG hub (roster, money, beaten counter). |
| `Assets/Scripts/Sacred/SacredShopScreen.cs` | RPG shop (buy and sell against the collection). |
| `Assets/Scripts/Sacred/SacredDeckScreen.cs` | RPG deck editor (main/extra limits, 3 copies). |
| `Assets/StreamingAssets/Sacred/opponents.json` | RPG opponent roster and their decks/rewards. |
| `Assets/StreamingAssets/Sacred/shop.json` | RPG shop stock, prices and flag-locked cards. |

### Sacred Cards RPG mode

The **Sacred RPG** button opens a progression layer on top of the same duel engine. It uses the
existing save system (`SaveData`: money, collection, deck, flags), the existing shop service
(`ShopService`) and the same card codex.

- Four opponents (`ines`, `ro`, `sable`, `voss`) with their own decks and escalating rewards;
  each win sets a flag, and the boss unlocks the strongest extra-deck cards in the shop.
- The shop sells cards into the collection and buys back at half price; some stock is limited and
  some cards are unlocked by beating an opponent.
- The deck editor pages through the whole codex, respects 40–60 main / 15 extra and 3 copies, and
  shows owned and deck counts. The deck is persisted in `SaveData`, so the standalone duel and
  the RPG mode share it.
- A duel from the RPG mode plays with the player's saved deck against the opponent's deck and
  returns to the hub with the reward applied.

## Tests

`Assets/Tests/PlayMode` (`NeonHarbor.Tests`) is a Unity Test Framework suite covering the
Sacred duel engine, the Last Crossing dialogue graphs and both broadcast endings, the four
harbor districts (grid size, connectivity, NPC/exit placement), save JSON round-trips, and the
overworld/shop/duel-screen wiring. `OcgBridgeTests` also plays a full duel against WindBot on
the real `ocgcore` and is skipped when the local native pieces are absent (see below).

### ocgcore duel (full TCG/OCG card pool)

`Assets/Scripts/Duel/` wraps EDOPro's open-source `ocgcore` (API v11) - the real rules engine
used by EDOPro - so every card in the TCG/OCG is enforced by the same code that powers the real
game. Card logic comes from the ProjectIgnis card scripts; none of it is stored in this repo.

The native pieces are local-only and never committed (see `.gitignore`):

| Path | Contents |
| --- | --- |
| `Assets/Plugins/x86_64/ocgcore.dll` | built from `edo9300/ygopro-core` (API v11) |
| `Assets/Plugins/x86_64/sqlite3.dll` | 64-bit SQLite for the Unity editor |
| `Local/WindBot/` | `WindBot.exe`, `cards.cdb`, `Decks/`, `bots.json` |
| `Local/CardScripts/` | `ProjectIgnis/CardScripts` (`c<code>.lua`, `constant.lua`, ...) |

`Local/` sits outside `Assets/` on purpose: Unity would otherwise import WindBot's 32-bit
`sqlite3.dll` as a plugin (clashing with the editor's 64-bit one) and generate `.meta` files
for all 23k card scripts. `LocalDuelPaths` resolves these folders and falls back to
`StreamingAssets` for builds.

Duels launched through `WorldController` (dialogue `duel:` actions) use this path, with WindBot
as the opponent. When the saved collection cannot field a legal deck, the player starts with the
**Starter Deck: Pegasus** preset (`Assets/StreamingAssets/Data/StarterDeckPegasus.ydk`, the official
50-card SDP list stored as passcodes). `OcgBridgeTests` plays a complete duel against WindBot and
asserts it reaches an end without retries.

- In the editor: **Window → General → Test Runner**, switch to **Play Mode**, then **Run All**.
- From the command line:

```bash
"<path-to-Unity>/Unity" -batchmode -projectPath . \
  -runTests -testPlatform PlayMode \
  -testResults results.xml -logFile tests.log
```

The tests boot the real game, but they redirect saves to `save.test.json`, so a test run never
touches your `save.json`.

## Project layout

```
Assets/
  Scenes/Main.unity          Main scene: camera, light, and the bootstrapper
  Scripts/
    Bootstrap/GameBootstrapper.cs   Entry point: services, screens, game flow
    Core/GameConfig.cs              Tunable duel rules
    Core/CardDefinition.cs          Card data model
    Core/CardDatabase.cs            Card registry + built-in starter set
    Core/GameState.cs               Runtime duel state
    UI/UIFactory.cs                 Code-only uGUI builders + IGameScreen
    UI/MainMenuUI.cs                Title screen
    UI/CollectionUI.cs              Card browser
    UI/DuelUI.cs                    Playable duel screen
    UI/CardView.cs                  Single card widget
    UI/SpriteLibrary.cs             Loads the generated PNG art from Resources
    Sacred/                     Master Rule 5 duel mode (engine, AI, codex, screen)
    Overworld/                  Top-down harbor (map data, procedural art, screen)
  Resources/Sprites/          Original generated art (portraits, card art, duel backdrop)
  StreamingAssets/Sacred/
    cards.json                  Sacred Cards card codex (40 cards)
    opponents.json              RPG mode opponents, decks and rewards
    shop.json                   RPG mode shop stock and prices
  StreamingAssets/Dialogue/
    harbor_vendor.json          Ines (shop + duel)
    old_ferryman.json           Old Ferryman (lore + a card)
    cranes_ro.json              Dockhand Ro (Cranes Row duel)
  Scripts/Duel/                   EDOPro/ocgcore client (dormant; needs native binaries)
Packages/manifest.json       2022.3-compatible package versions
ProjectSettings/             Editor/version and player settings for 2022.3.55f1
```

## Extending

- Add cards by creating a **Neon Harbor Duels → Card** asset, or append entries to
  `CardDatabase.BuildStarterSet()`.
- Tune starting health, mana, hand size, and deck size in `GameConfig`
  (the bootstrapper creates a default instance at runtime).

## Version compatibility

The project is pinned to Unity 2022.3.55f1. Package versions in
`Packages/manifest.json` are the ones shipped with the 2022.3 LTS registry
(`com.unity.textmeshpro 3.0.7`, `com.unity.timeline 1.7.6`,
`com.unity.visualscripting 1.9.4`, `com.unity.collab-proxy 2.7.1`,
`com.unity.inputsystem 1.7.0`, `com.unity.nuget.newtonsoft-json 3.2.1`, and the
`com.unity.modules.*` 1.0.0 set).

**Active Input Handling** is set to **Both** (`activeInputHandler: 2`) so the
legacy `StandaloneInputModule` used by the code-built uGUI and the new Input
System (`GridPlayerController`) work side by side. Changing it requires an
editor restart.

`Assets/Scripts/NeonHarbor.asmdef` references the `Unity.InputSystem` and
`Unity.Newtonsoft.Json` assemblies; both packages must stay in the manifest.


## Episode authoring and Memory Duels

Follow [EPISODE_DESIGN_LOGIC.md](EPISODE_DESIGN_LOGIC.md) for the first two episodes and future scripts. Play story duels as the lead. Inside a machine, open Esc and choose Memory Duels after a side match resolves. A win unlocks the other side of that matchup. Episode 2 continues after either completed Pegasus result.

## MainDebug playtesting

Open Assets/Scenes/MainDebug.unity in the Editor and press Play. Focus the Game view. These controls also work in a development build of this scene.

- F10 opens the panel from the menu or during play. Choose machine 1-8, type the episode number and press Start episode. Re-select an episode to restart it.
- F6 and F7 start the previous or next episode on the current machine. Finish an active duel first.
- F9 wins the current duel, including its opening hand game. Auto-win every duel stays on until unticked or you stop playing. Memory Duel wins use their normal reverse unlock.
- MainDebug uses playtest.json. The first session copies the regular save if present. Later sessions use the separate debug file. Jumping rebuilds the selected machine's completion flags and resets its checkpoint without granting skipped rewards. Inventory, optional memory flags and outside story state remain in the debug save.
