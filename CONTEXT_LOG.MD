# CONTEXT_LOG.MD — Neon Harbor Duels

> **READ THIS FILE FIRST, IN FULL, AT THE START OF EVERY SESSION. UPDATE IT BEFORE YOU STOP.**
> It is the single source of truth for what this project is, what is done, what is only *claimed* done, and what to do next.
> It must make sense to any agent or human, regardless of which AI model or tool they use.

---

## 0. Agent protocol (mandatory)

### 0.1 Start of session
1. Read this whole file. Then read `README.md` for setup steps.
2. Read **§3 Status dashboard** and **§9 Known issues**, then pick the **first unchecked item in the lowest-numbered unfinished milestone** (§8) unless the user says otherwise.
3. Append a new row to **§12 Session log** with the date, your agent/model name, and your intended goal. Do this *before* writing code.
4. If the user's request conflicts with this file, follow the user, then record the change in **§11 Decision log**.

### 0.2 During the session
- Work one milestone item at a time. Do not mark an item done because the code *exists*; mark it per the status legend below.
- Never invent byte layouts, API signatures, card codes, or file formats. Verify against the reference sources in §6 and cite where you checked (file + function) in the item's note or the decision log.
- Keep changes small and compilable. If you cannot compile or run (no Unity/.NET), say so in the session log and keep the item at `[~]`.
- Do not add content copied from any commercial game (see §2.3). Placeholder and original content only.

### 0.3 End of session (do all of these)
1. Update every checklist item you touched, using the legend.
2. Update §3 (dashboard counts and "Next action").
3. Add new bugs/risks to §9; move fixed ones to the "Resolved" list with the date.
4. Finish your §12 session-log row: what changed, what was verified (and how), what was *not* verified.
5. If you changed architecture, file layout, protocols or data formats, update §5 and/or §7.
6. Never delete history. Strike through or move to "Resolved"; do not rewrite old log rows.

### 0.4 Status legend
| Mark | Meaning |
|------|---------|
| `[ ]` | Not started |
| `[~]` | **Written but unverified** — code/data exists, has *not* been compiled and/or run and observed working |
| `[x]` | **Done and verified** — compiled AND observed working (state how in the note, e.g. "ran DuelConsoleTest, bot took a turn") |
| `[!]` | Blocked — add the blocker in the note |
| `[-]` | Dropped on purpose — add the reason in the Decision log |

Only a human-observed or tool-observed run may turn `[~]` into `[x]`. "I read the code and it looks right" does not.

---

## 1. One-paragraph summary

**Neon Harbor Duels** is an original single-player 2D top-down card-duel RPG built in **Unity 6 LTS (6000.0, 2D URP)**. The player walks around a small harbor city, talks to characters, buys cards at shops, builds a deck from their collection, and duels NPCs. Duel rules are enforced by EDOPro's open-source **`ocgcore`** (native library, API v11). AI opponents are an **unmodified WindBot** that connects to a tiny local YGOPro-protocol host that the game runs on `127.0.0.1`. The city, characters, story, text and art are original and are to be authored for this project.

---

## 2. Vision, scope and rules of engagement

### 2.1 Target experience
- Walk → talk → shop → build deck → duel → earn money/cards → unlock more of the city. A complete loop in 30–60 minutes of play for the first release.
- Offline, single player, Windows first (the reference setup uses a Windows Unity install and a Windows WindBot build). Other platforms are stretch goals.

### 2.2 In scope (v1.0)
- One city hub (≥ 4 districts/maps), ≥ 8 NPCs, ≥ 5 duelable opponents with distinct WindBot decks, 2 shops, a deck editor, save/load, a story flag system, a complete duel UI with card images (user-supplied), basic audio.

### 2.3 Legal and content rules (non-negotiable)
- **This is an original game.** It is *not* a copy or port of any commercial game's map, dialogue, characters, art or music. Do not recreate a specific commercial game's overworld, scripts, character designs, or text. If asked to, make an original instead.
- Card game data (`cards.cdb`, card Lua scripts, card images) come from the **user's own** installs of open-source projects (ProjectIgnis / EDOPro). Do not commit them to this repo and do not paste them into docs. Card *codes* in sample data are references into the user's database.
- Licenses to respect before distribution: `ocgcore` is **AGPL-3.0**; WindBot and ProjectIgnis card scripts have their own licenses; `SQLite.cs` (sqlite-net) is MIT. Record any new third-party code in §10.
- Do not copy copyrighted text (lyrics, book passages, etc.) into dialogue or docs.

### 2.4 Out of scope for v1.0
- Online play / matchmaking, rated play, replays, mobile builds, Workshop/mod tools.

---

## 3. Status dashboard (UPDATE EVERY SESSION)

Session 44. MainDebug playtest controls compiled and verified offline. No milestone gate changes.

Session 43. Episode 3 ocean liner maps implemented. Unity playtest pending. Milestone counts unchanged.

Session 42. LK_STANDARD.md and the offline evidence desk cover 86 imported episodes. Gameplay milestone counts unchanged.

**Session 41** Machine 1 staging covers 86 imported episodes. No milestone gate changes pending Unity playtesting.

**Session 40, 2026-12-21** Two authored opening episodes, 64 Machine 1 replay entries including provisional later matches. Milestone gate counts unchanged.

**Last updated:** 2026-12-21 by Hy4 flash Free, Session 32 (machine 1 is now a walkable Yugi RPG, verified in a worktree).

| Milestone | Title | Items | `[x]` | `[~]` | `[ ]` | Gate |
|---|---|---|---|---|---|---|
| M0 | Toolchain & environment | 11 | 0 | 0 | 11 | Unity opens project; all native pieces present |
| M1 | First compile & smoke test | 10 | 1 | 0 | 9 | Bot takes a turn in `DuelConsoleTest` |
| M2 | Duel engine correctness | 22 | 0 | 11 | 11 | A full duel completes, both sides, no stalls |
| M3 | Real duel UI | 14 | 0 | 0 | 14 | Duel is playable with mouse, art, animation |
| M4 | Overworld core | 14 | 0 | 5 | 9 | Walk between 2+ maps with collisions |
| M5 | Dialogue & NPCs | 12 | 0 | 7 | 5 | NPC conversations drive shop, duel, flags |
| M6 | Collection, shop, deck editor | 13 | 0 | 9 | 4 | Buy → build deck → duel loop |
| M7 | Content: city, story, opponents | 16 | 0 | 7 | 9 | Content-complete vertical slice |
| M8 | Save, settings, audio, polish | 12 | 0 | 5 | 7 | Quit/resume without loss |
| M9 | QA, tests, packaging, licensing | 12 | 0 | 0 | 12 | Release candidate |

**Honest state of the codebase (2026-12-18, Session 5):** the Unity project **compiles cleanly in Unity 2022.3.55f1** (batchmode import, 0 errors) and a 34-test PlayMode suite passes in Unity: district grids and connectivity, all campaign graphs and both broadcast endings, save JSON round-trip, Ines' stall purchase, district travel, duel-screen start, generated art loading, and AI-vs-AI duels on the Sacred engine. The ocgcore/WindBot path in `Assets/Scripts/Duel/` is still **dormant and unverified** - it needs the native library and card data. Nobody has played the game by hand yet; UI layout, feel and difficulty still need a human.

**Session 2 note (2026-12-18).** The repository is no longer on the Session-1 plan: it is a clean **Unity 2022.3.55f1 LTS** project (built-in RP, code-only uGUI) and the ocgcore/WindBot duel path is dormant because `libocgcore`, `cards.cdb` and the Lua scripts are not shipped. Duels run on a hand-written Master Rule 5 engine plus a JSON codex (`Assets/Scripts/Sacred/`), with a progression layer on top (`SacredRpg`). The overworld added this session is code-drawn (`Assets/Scripts/Overworld/`) and is now the entry screen. All of it is still unverified.

**Historical backlog:** The ocgcore path is now live locally (`OcgBridgeTests` plays a full duel, 80/80 PlayMode tests pass); next is manual play of `DuelDebugView` in Unity and improving WindBot's showing. Run BinderTests and verify F8 in MainDebug and Main with the local image collection. Check Grant +3, close and reopen, Owned and deck validity. Verify M after admissions, deck loan versus F8 deck, DP purchase, six clears and Sorn gate in PlayMode. Run Unity 2022.3.55f1 PlayMode including CrownTests, check keyboard/mouse, F8, travel, victory/withdraw, save reload and ending. Prior work: Put local data in Assets/Cards and run ImportCards.bat without arguments on Windows, then check F8 art and hand images.  Run all PlayMode tests including LocalDeckTests and Neon Harbor > Check duel rules. Exercise F8 draft/save/cancel, post-victory return and protected saves on a copy. Session 5 baseline follows. Have a person play Last Crossing from a fresh save in Unity and judge the layout and both broadcasts (the graph logic itself is now covered by `CampaignGraphTests`). Next engineering work: fix R-21 (dialogue after a duel is lost), grant starter cards (M6-05), add the save-version field (M8-04), and give the AI card-setting/positioning smarts (R-24). The old M0/M1 ocgcore items are unblocked now that the native pieces are built locally.

**Session 31 state (2026-12-20).** The eight-machine plot change is implemented: `Simulation` now uses per-machine episode counts (224/180/154/146/148/120/92/151 = 1,215 playable duels), `crown.sim.<m>.<n>` flags with migration from the old six-machine layout, a paginated episode list, and a Sorn gate on eight clears. The nine-room Crown narrative is intentionally unchanged (user decision). Episode opponents and story decks are approximations mapped to existing codex presets; protagonist portraits reuse existing original art. Verified: batchmode compile in an isolated worktree (0 errors) and a full PlayMode run (121 tests, 115 passed, 0 failed, 6 skipped native-only). The main project could not be tested directly because the user's Unity editor held it open. The 4×2 machine grid, 9-per-page episode list and 1,215-episode flow have **not** been seen in play.

**Session 32 state (2026-12-21).** The episode-select approach was rejected by the user and superseded. Machine 1 now opens a **walkable RPG**: you are Yugi Muto in Domino City, with a classroom (Joey, Kaiba, Tea), an after-school street, and Grandpa's card shop. Episode one unfolds through talking and walking; duels offer Yugi's story deck or the player's deck; Esc → Leave machine returns to Nico. New maps are in `HarborMap.cs`, the screen is `Assets/Scripts/Series/YugiWorldScreen.cs`, five generated character sprites are in `Assets/Resources/Sprites/Actors/`, and a main-menu button reaches it directly. Verified: batchmode compile (0 errors) and 124 PlayMode tests (118 passed, 0 failed, 6 skipped) in an isolated worktree; three new `YugiWorldTests` pass. Machines 2–8 still use the old episode list. Nobody has played the Yugi world by hand.

**Next action:** Playtest Episode 3 flashbacks and returns in Unity. Test Episode 2 and memory returns using EPISODE_DESIGN_LOGIC.md. Playtest new and migrated saves in Unity, including outside losses and the tower. Audit Machine 1 match timing and replace the other seven machines' repeated encounters with authored scenes.

---

## 4. Environment & prerequisites

| Item | Where / how | Status |
|---|---|---|
| Unity 6 LTS (6000.0.x), 2D URP | `C:\Program Files\Unity` on the user's PC (not reachable from the cloud sandbox) | user-side |
| `ocgcore` shared library (API v11) | Built 2026-12-19 from `edo9300/ygopro-core` with meson + VS 2019 MSVC into `Assets/Plugins/x86_64/ocgcore.dll` (gitignored; source clone in `Local/ygopro-core`) | built locally |
| WindBot build | Built 2026-12-19 from `ProjectIgnis/windbot` (MSBuild, x86) into `Local/WindBot/` (gitignored; clone in `Local/windbot`) | built locally |
| Card scripts | `ProjectIgnis/CardScripts` cloned into `Local/CardScripts/` (gitignored; outside Assets so Unity does not import 23k Lua files) | fetched locally |
| `cards.cdb` | `ProjectIgnis/BabelCDB` (`cards.cdb`, 14,798 cards) at `Local/WindBot/cards.cdb` (gitignored) | placed locally |
| Native SQLite | 64-bit `sqlite3.dll` in `Assets/Plugins/x86_64/` for the Unity editor; WindBot ships its own 32-bit copy (gitignored) | placed locally |
| .NET / Unity compile | Unity 2022.3.55f1 installed on the user's PC; no standalone .NET SDK (only the runtime) | user-side |

Cloud sandbox note: the agent sandbox used in Session 1 is Linux with no Unity. Reference repos were cloned to `/home/claude/ref/ygopro-core` and `/home/claude/ref/windbot` (shallow). They may not exist in a new session — re-clone (`git clone --depth 1`) from GitHub when you need to verify a layout.

---

## 5. Architecture

DeckDebugMode in MainDebug enables F10 episode selection, F6/F7 navigation and F9 or continuous wins in Editor and development builds. SaveData.BeginPlaytest isolates playtest.json.

EpisodeStage.Liner supplies 40 x 23 collision grids and actor slots. RpgArt.Render uses full map artwork from Series/Art/Liner*.png. Episode 4 reuses the promenade.

BuildLKStandard.py compiles Docs/LK_Explorer.html and evidence indexes from local scripts, staging, transcripts and Docs/LK_Readings.tsv.

StageMachineOne.py builds Series/Blocking.json from imported data. EpisodeStage.Build makes runtime maps. See EPISODE_DESIGN_LOGIC.md.

Machine stories use travel, talk, walk, memory and duel scenes. See EPISODE_DESIGN_LOGIC.md for catalog fields, checkpoint migration and replay flags.

```
Overworld  (GridPlayerController, Npc, MapExit)
  └─ Dialogue (DialogueRunner + JSON graphs)   actions: shop:<id> duel:<id> flag:<n> give:<code>
       ├─ Shop   (ShopInventory JSON -> ShopService)  + SaveData (money, collection, flags)
       └─ Duel   (WorldController.StartDuel -> DeckBuilder -> DuelDebugView.Begin -> DuelSession)
                     DuelSession
                       ├─ OcgDuel             P/Invoke over ocgcore (OcgNative)
                       ├─ YgoProLoopbackHost  127.0.0.1 YGOPro-protocol host: human = seat 0, WindBot = seat 1
                       └─ WindBotLauncher     spawns WindBot.exe -> connects to the host
```

### 5.1 File map (all under `Assets/Scripts/` unless noted)
| File | Responsibility |
|---|---|
| `NeonHarbor.asmdef` | One assembly, `allowUnsafeCode`, refs InputSystem + Newtonsoft |
| `Duel/OcgNative.cs` | Native structs + `DllImport`s for ocgcore v11 |
| `Duel/OcgDuel.cs` | Safe wrapper: create duel, add cards, process, drain messages, set response; `ICardSource`, `IScriptSource` |
| `Duel/YgoProLoopbackHost.cs` | TCP host, lobby handshake with WindBot, duel loop, hidden-info masking (draws only), human/bot response routing |
| `Duel/WindBotLauncher.cs` | Starts `WindBot.exe` with Name/Deck/Host/Port args |
| `Duel/DuelSession.cs` | Glue for one duel + events (Message, Prompt, Finished, Failed) |
| `Duel/DuelProtocol.cs` | Message ids; parsers for idle/battle commands and prompts; reply builders |
| `Duel/DuelState.cs` | Client mirror of visible duel: LP, turn/phase, lists, slot-based fields, last attack |
| `Duel/DuelDebugView.cs` | OnGUI duel screen; launchable via `Begin(...)`; handles all prompts listed in §7.3 |
| `Duel/DuelConsoleTest.cs` | Smoke test MonoBehaviour: ends turn, declines the rest |
| `Data/CdbCardSource.cs` | `ICardSource` over `cards.cdb` (+ `Name()`, `Describe()`) |
| `Data/FolderScriptSource.cs` | `IScriptSource` over a folder of Lua |
| `ThirdParty/SQLite.cs` | sqlite-net single file (MIT) |
| `Overworld/GridPlayerController.cs`, `Npc.cs` | Tile movement, interact, NPC, `MapExit` |
| `Dialogue/DialogueRunner.cs`, `SaveData.cs` | Graph runner (pausable), persistent save model |
| `Shop/ShopService.cs` | `ShopInventory` (JSON-loadable), buy/sell rules |
| `World/WorldController.cs` | Auto-boots world services; routes `shop:`/`duel:` actions; `DeckBuilder` |
| `World/DialogueUI.cs`, `ShopUI.cs` | OnGUI dialogue box, shop screen, notice box |
| `Tests/PlayMode/` | Unity Test Framework suite: maps, campaign graphs, save JSON, overworld integration, AI-vs-AI duel soak (`NeonHarbor.Tests.asmdef`, excluded from builds by `UNITY_INCLUDE_TESTS`) |
| `StreamingAssets/Dialogue/*.json` | Dialogue graphs |
| `StreamingAssets/Data/opponents.json`, `shops/*.json` | Opponent and shop data |

### 5.2 Threading model (important)
- `OcgDuel` is **not thread-safe**. It is created and driven entirely on the host's background thread (`YgoProLoopbackHost.Run`).
- Duel events (`Message`, `Prompt`, `Finished`, `Failed`) fire on that thread. The UI must queue them and apply on the main thread (`DuelDebugView` does this with a lock + queues).
- `DuelSession.Dispose()` is called from the main thread while the duel thread may still be running → **race risk** (see §9, R-03).

### 5.3 Data formats
- **Dialogue JSON:** `{ "nodes": { "<id>": { speaker, text, next, action, requiresFlag, elseNext, choices:[{text,next,action}] } } }`. Actions that return "paused" (`shop:`, `duel:`) hold the dialogue until `DialogueRunner.Resume()`.
- **Shop JSON:** `{ "shopId", "entries":[{ cardCode, price, stock(-1 = unlimited), requiresFlag }] }`.
- **Opponents JSON:** `{ "<id>": { displayName, windBotDeck, rewardMoney, rewardCards[], winFlag } }`.
- **Save:** `Application.persistentDataPath/save.json` via Newtonsoft (`money`, `collection{code:count}`, `deck`, `flags`). `Dictionary<uint,int>` and `HashSet<string>` round-trip is **untested**.

---

### Session 6 local card workflow
ImportCards.py reads local CDB/JSON into StreamingAssets/Sacred/local-library.json. IDs use a billion offset. Catalogue entries are searchable; only supported normal and normal tuner records go into CardCodex. F8 in OverworldScreen opens LocalLibrary. One draft, saved via SaveData.deck. Built-in and imported cards share the editor. Save format v1 reads unversioned data; SaveData.PathOverride retained.
Night Watch carried forward: custom engine, new art, Link-2, Pendulum, corrected opening/overlay mechanics. Fixed assigned extra zones, simplified targets, fusion and chains remain.

### Crown of Memory • Session 9
GameBootstrapper.ShowCrown opens CrownCampaign on a transparent screen. Resources/Crown/Route.txt columns: map index, actor key, first/last Story.txt line inclusive (one-based), feet x/y in 1280×720 coordinates, action, objective. Rivals.txt is JSON keyed by actor, with boss reserved for final Sorn. Keep row order stable for saved crownStep. Nine keepsakes and one-time prizes use crown.* flags. Card inventory, deck and credits are shared with Last Crossing. Map positions and existing flags are independent.
Run python CheckCrown.py with Pillow. PlayMode coverage is pending. No new native dependencies.

## 6. Reference sources (verify here, do not guess)

| Topic | Where to check |
|---|---|
| ocgcore C API, structs | `ygopro-core/ocgapi.h`, `ocgapi_types.h` (API v11) |
| Message ids, flags, races, attributes | `ocgapi_constants.h` |
| Prompt layouts and **reply parsing** | `playerop.cpp` (`field::process(SelectXxx)`) |
| Message writers (move, draw, attack, swap, pos change) | `operations.cpp`, `field.cpp`, `processor.cpp` |
| `loc_info` wire format (10 bytes: u8 con, u8 loc, u32 seq, u32 pos) | `duel.cpp` / `ocgapi_types.h` |
| WindBot lobby/handshake, packet framing, message enums | `windbot/Game/GameClient.cs`, `GameBehavior.cs`, `GamePacketFactory.cs`, `YGOSharp.Network/Enums/*` |
| Card DB schema | `cards.cdb` tables `datas`, `texts` |

Core buffer framing: `OCG_DuelGetMessage` returns repeated `[u32 size][size bytes]`, first byte of each = message id.
Network framing (host↔WindBot): `[u16 LE length][u8 id][payload]`, length includes the id byte.

---

## 7. Game design

### 7.1 World (placeholders — replace with authored content, keep originals)
- **Setting:** Neon Harbor, a rain-lit port city. Districts (v1.0 target): *Ferry Landing* (start, shop), *Cranes Row*, *Market Arcade*, *Old Lighthouse* (final area). Names are placeholders and may change; log renames in §11.
- **Tone:** light, brisk, slightly noir. Short dialogue (≤ 3 lines per beat).
- **Characters in sample data:** *Ines* (vendor and first opponent). All others TBD in M7.

### 7.2 Core loop and progression
1. Start with 500 money and an empty collection (first-time flow must grant or sell a starter set — see M6-05).
2. Buy/sell cards, build a ≥ 40-card deck (`DeckBuilder` currently auto-builds from the collection; a real editor is M6).
3. Duel NPCs → money, cards, flags that open shops/areas.
4. Final opponent in the Old Lighthouse ends v1.0.

Economy (initial values, tune in M7): sell price = ½ shop price (50 if unlisted); duel rewards 300–1500 money; locked stock gated by flags.

### 7.3 Duel rules and prompt coverage
Rules: ocgcore with `DuelModeMr5` flag set (Master Rule 5 bits from `ocgapi_constants.h`), 8000 LP, 5-card hand, 1 draw/turn. Human always seat 0 and goes first (no rock-paper-scissors yet).

| Prompt / message | Parsed | UI | Notes |
|---|---|---|---|
| Idle command (11) | `[~]` | `[~]` | reply `(index<<16)|kind` |
| Battle command (10) | `[~]` | `[~]` | attacker seq is **u8** |
| Yes/No (13), Effect Yes/No (12) | `[~]` | `[~]` | reply int32 0/1 |
| Option (14) | `[~]` | `[~]` | reply index |
| Position (19) | `[~]` | `[~]` | reply position bit |
| Select card (15) | `[~]` | `[~]` | reply `int32 0, u32 n, u32 idx…` |
| Select chain (16) | `[~]` | `[~]` | reply index or -1 |
| Select place/disfield (18, 24) | `[~]` | `[~]` | reply 3 bytes per zone; bit layout in `Prompt.ZoneBit` — **check first** |
| Select tribute (20) | `[~]` | `[~]` | sum of release params ≥ min |
| Announce race/attribute/number (140/141/143) | `[~]` | `[~]` | bitmask / bitmask / index |
| Select unselect card (26) | `[~]` | `[~]` | reply `int32 1, int32 idx` |
| Select sum (23) | `[ ]` | `[ ]` | auto-declined (-1) — **can stall** |
| Select counter (22) | `[ ]` | `[ ]` | auto-declined |
| Sort card/chain (25, 21) | `[ ]` | `[ ]` | auto-declined |
| Announce card (142) | `[ ]` | `[ ]` | auto-declined |
| Rock-paper-scissors (132) | `[ ]` | `[ ]` | host skips it |
| MSG_RETRY (1) | `[ ]` | `[ ]` | not surfaced to the player |

### 7.4 UI direction
- v1.0: replace OnGUI screens with uGUI or UI Toolkit; card images are loaded from a user-provided folder; 16:9, gamepad + mouse + keyboard.
- Duel screen layout: opponent field top, player bottom, hand along the bottom edge, graveyard/banished/deck piles at the sides, chain/log panel on the right, phase bar, LP bars.

---

### Last Crossing
Ines hears a stranded ferry. Ro uncovers a missing bell. Sable identifies a hidden wreck. Voss yields the beacon. The ferryman witnesses the consequences.
Districts run west to east on row 12, connected both ways. NPC tiles below.

| Victory / flag | Unlock |
|---|---|
| beat_ines (Landing 14,9) | Ro (Cranes Row 12,16) |
| beat_ro | Sable (Market 20,10) |
| beat_sable | Voss (Beacon 20,10) |
| beat_voss | Speak again to choose broadcast |
| public_log | Public ending variant |
| signal_sent | Ferryman (Landing 10,19) |
| homecoming | Postgame |

## 8. Milestones and checklists

- [~] Episode 3 boarding, promenade, cabin and swimming layouts. Check dialogue placement, gangway and ladder in Unity.

- [~] Staged imported routes and playable flashbacks. Check the Episode 3 sea rescue and multi-cut returns in 74 and 144 in Unity.

- [~] Episode 2 and machine-only Memory Duels compiled and checked offline. Verify pause, reverse, resume, Pegasus and Episode 3 handoff in Unity.

Each item: `ID` — description — **Done when** (acceptance). Current marks reflect Session 1.

### M0 — Toolchain & environment
- [ ] **M0-01** Install/verify Unity 6000.0 LTS with 2D + URP modules. *Done when:* Unity Hub lists it; a blank 2D URP project runs.
- [ ] **M0-02** Open `NeonHarborDuels/` as a project. *Done when:* Unity imports without package-resolution errors (check `Packages/manifest.json` versions resolve; fix versions if not).
- [ ] **M0-03** Build `ocgcore` v11 as a shared lib named `ocgcore` for Windows x64. *Done when:* `ocgcore.dll` exists and exports `OCG_GetVersion`, `OCG_CreateDuel`, etc. (`dumpbin /exports`).
- [ ] **M0-04** Copy it to `Assets/Plugins/x86_64/` and set the import settings (x86_64, Windows, Editor). *Done when:* Unity shows no plugin-load warning.
- [ ] **M0-05** Build WindBot; copy to `StreamingAssets/WindBot/` with `Decks/`, `bots.json`. *Done when:* `WindBot.exe` runs standalone and prints usage/connect errors, not missing-file errors.
- [ ] **M0-06** Place `cards.cdb` in `StreamingAssets/WindBot/`. *Done when:* opening it in a SQLite browser shows `datas` and `texts`.
- [ ] **M0-07** Place native `sqlite3.dll` in `Assets/Plugins/x86_64/`. *Done when:* `new CdbCardSource(path)` opens without `DllNotFoundException`.
- [ ] **M0-08** Fetch ProjectIgnis card scripts to a local folder. *Done when:* `c46986414.lua`-style files and `constant.lua`, `utility.lua` exist; `DuelDebugView.scriptsFolder` points to them.
- [ ] **M0-09** Create a test scene with an empty GameObject carrying `DuelConsoleTest` (or `DuelDebugView` with `autoStart` on). *Done when:* scene saved.
- [ ] **M0-10** Confirm WindBot arg names match `WindBotLauncher` (`Name`, `Deck`, `Host`, `Port`, `Version`, `DbPath`, `AssetPath`). *Done when:* checked against `windbot/Program.cs`/`WindBotInfo`; fix launcher if different. *(Unverified in Session 1.)*
- [ ] **M0-11** Add a `.gitignore` (Library/, Temp/, Logs/, UserSettings/, *.csproj, *.sln, native card data) and init git. *Done when:* clean `git status` after first import.

### M1 — First compile & smoke test
- [x] **M1-01** Fix all compile errors on first open. *Done when:* Console shows 0 errors. Log fixes in §12. *Verified 2026-12-18 (Session 5): Unity 2022.3.55f1 batchmode imported the project with 0 compile errors. The only fixes this session were in the new test assembly's asmdef (Newtonsoft and a missing namespace).*
- [ ] **M1-02** Verify `OcgNative` struct layouts and callback signatures against `ocgapi.h` / `ocgapi_types.h` (field order, `OCG_DuelOptions`, `OCG_CardData`, reader/script/log/done callbacks, `OCG_NewCardInfo`, return types). *Done when:* each struct checked line by line; note any change in §11. *(Written from memory of the header in Session 1 — high risk.)*
- [ ] **M1-03** Verify `OCG_GetVersion` returns major 11 from the built library. *Done when:* `OcgDuel.Create` passes the version check.
- [ ] **M1-04** Verify the host handshake constants and `HostInfo` layout (`ServerHandshake`, field order/padding) against `GameBehavior.cs`. *Done when:* WindBot proceeds past `JoinGame` instead of disconnecting.
- [ ] **M1-05** Confirm WindBot connects and sends `UpdateDeck`. *Done when:* host log shows deck parsed; deck count matches the bot deck file.
- [ ] **M1-06** Confirm `MSG_START` seat handling (host sends byte `1` for seat 1). *Done when:* WindBot's own log shows it knows it is second; verify against `GameBehavior` `MSG_START` handling.
- [ ] **M1-07** Run `DuelConsoleTest`: duel starts, messages log, human ends turn, bot acts. *Done when:* console shows bot-originated messages (summon/set/draw) over ≥ 2 turns. **Gate for M1.**
- [ ] **M1-08** Add structured logging (host, core log handler, WindBot stdout) to a file under `persistentDataPath/logs/`. *Done when:* a failed duel produces a readable log.
- [ ] **M1-09** Surface `OcgDuel.Log` (Lua errors) in the Unity console with the failing script name. *Done when:* a deliberately broken script shows a clear error.
- [ ] **M1-10** Record the first real console log in §12 and update §3.

### M2 — Duel engine correctness
Engine/host/state, verified by real duels.
- [~] **M2-01** `OcgDuel` wrapper (create, add card, start, process, drain, respond, dispose). *Note:* written Session 1.
- [~] **M2-02** `YgoProLoopbackHost` lobby + duel loop + bot reader thread.
- [~] **M2-03** Extra-deck split by card type (`ExtraTypes` mask) for WindBot's deck.
- [~] **M2-04** Hidden-info masking for `MSG_DRAW` (count is **u32 at offset 2**, entries from offset 6).
- [~] **M2-05** `IdleCommand`/`BattleCommand` parsers + replies.
- [~] **M2-06** Prompt parsers: yes/no, effect yes/no, option, position, card, chain, place, tribute, announce×3, unselect.
- [~] **M2-07** `DuelState`: LP, turn, phase, lists, slot fields, overlays, pos change, swap, last attack.
- [~] **M2-08** `CdbCardSource` (stats, setcodes, pendulum scales, link marker) + names/descriptions.
- [ ] **M2-09** Verify card-data mapping against core expectations (level encoding, `def` as link marker, setcode packing). *Done when:* a Link/Pendulum/Xyz monster summons correctly in a test duel.
- [ ] **M2-10** Implement `MSG_SELECT_SUM` (Synchro/Ritual materials) from `playerop.cpp` + reply format. *Done when:* a Synchro Summon completes.
- [ ] **M2-11** Implement `MSG_SELECT_COUNTER`. 
- [ ] **M2-12** Implement sort-card / sort-chain prompts (or send the default order and document).
- [ ] **M2-13** Implement announce-card (type a card name; filter by opcodes).
- [ ] **M2-14** Surface `MSG_RETRY` to the UI and re-ask the same prompt instead of silently looping.
- [ ] **M2-15** Rock-paper-scissors / first-player choice (or document "human first" as a design decision).
- [ ] **M2-16** Mask *all* hidden information sent to the bot and to the human UI (hand moves, set cards, shuffles, face-down monsters, deck reveals) per the YGOPro server's rules.
- [ ] **M2-17** Handle WindBot crash/disconnect and core exceptions: show an error, end the duel cleanly, no frozen UI.
- [ ] **M2-18** Fix the dispose race between the main thread and the duel thread (see R-03).
- [ ] **M2-19** Full-duel soak test: 20 duels vs. 3 different bot decks, zero stalls. *Gate for M2.*
- [~] **M2-20** Mirror more events in `DuelState` (battle results, counters, equips, chain links, shuffle).
- [~] **M2-21** `DuelConsoleTest` harness (auto-end-turn).
- [~] **M2-22** `DuelSession` events wiring.

### M3 — Real duel UI (replace `DuelDebugView` OnGUI)
- [ ] **M3-01** Choose uGUI vs UI Toolkit; record in §11.
- [ ] **M3-02** Duel scene/prefab layout (fields, hand, piles, LP, phase bar).
- [ ] **M3-03** Card view prefab: face-up/down, ATK/DEF orientation, overlay count, counters.
- [ ] **M3-04** Card image loader from a user folder (`<code>.jpg`), with a fallback frame + text.
- [ ] **M3-05** Hand interaction: hover zoom, click to open the action menu (summon/set/activate).
- [ ] **M3-06** Replace button lists for all prompts in §7.3 with in-world selection (click zones/cards).
- [ ] **M3-07** Card detail panel (name, stats, effect text from `texts`).
- [ ] **M3-08** Chain UI: chain stack display, "chain?" prompt that does not flood on every event.
- [ ] **M3-09** Animations: draw, summon, set, flip, attack, destroy, LP change (keep skippable).
- [ ] **M3-10** Battle UI: attack arrow, target choice, damage numbers.
- [ ] **M3-11** Log/history panel with readable lines for each message.
- [ ] **M3-12** Gamepad + keyboard navigation and focus.
- [ ] **M3-13** Result screen: win/lose/draw, rewards, continue.
- [ ] **M3-14** Performance pass: no per-frame allocations from OnGUI-era code. *Gate:* a full duel is playable with the mouse alone.

### M4 — Overworld core
- [~] **M4-01** Tile-by-tile movement + interact (`GridPlayerController`, new Input System actions required). *Note 2026-12-18:* a code-driven controller (`OverworldScreen`) now moves the player smoothly with collision and an interact key; it uses the legacy `Input` class, not an InputActionAsset (see §11).
- [~] **M4-02** `Npc` component (talk via dialogue JSON). *Note 2026-12-18:* NPCs are spawned from the map data and talk through the dialogue JSONs.
- [~] **M4-03** `MapExit` scene transition + `PendingSpawn` (spawn placement **not implemented** — see M4-05). *Note 2026-12-18:* district changes are an in-place map swap with a fade, not a scene load; spawn points are explicit per exit.
- [~] **M4-04** Auto-boot `WorldController` in every scene. *Note 2026-12-18:* unchanged; the new overworld screen does not use `WorldController` (its ocgcore/WindBot duel path is dormant).
- [~] **M4-05** (partial) Input lock while dialogue/shop/duel is open. *Note 2026-12-18:* movement is locked while dialogue, the shop, the pause menu or a fade is open.
- [-] **M4-06** Create InputActionAsset (Move, Interact, Cancel, Menu); bind to the controller. *Dropped for now:* the overworld uses `UnityEngine.Input` (activeInputHandler is `Both`). Revisit if gamepad support is wanted.
- [-] **M4-07** Tilemap authoring conventions (layers: Ground, Decor, Solid, Above; collider setup). *Dropped for now:* districts are ASCII tile grids painted into a texture (see §11).
- [~] **M4-08** Spawn-point component + apply `MapExit.PendingSpawn` on scene load. *Note 2026-12-18:* the player's district and tile are persisted in `SaveData` (`mapId`, `posX`, `posY`).
- [~] **M4-09** Camera follow with bounds (Cinemachine 2D or custom). *Note 2026-12-18:* custom follow clamped to the district bounds.
- [ ] **M4-10** Player/NPC sprite animation (4-direction walk, idle). *Still to do.*
- [~] **M4-11** NPC patrol/facing; interact prompt icon. *Note 2026-12-18:* the interact prompt ("E Talk to …") exists; no patrol or facing yet.
- [~] **M4-12** Scene loader with fade + persistent services (no duplicate `World` object on reload). *Note 2026-12-18:* a fade exists; there is no scene reload.
- [~] **M4-13** Pause/menu screen (resume, save, settings, quit). *Note 2026-12-18:* Esc opens resume / save / collection / main menu / quit. No settings yet.
- [~] **M4-14** Build the first two maps: Ferry Landing + Cranes Row. *Gate:* walk between them with collisions and return. *Note 2026-12-18:* both districts are authored (40×24 tiles) and linked by the east road; **not yet observed in play**.

### M5 — Dialogue & NPCs
- [~] **M5-01** `DialogueGraph` JSON + `DialogueRunner` with flags and conditional nodes.
- [~] **M5-02** Pausing actions (`shop:`, `duel:`) with `Resume()`.
- [~] **M5-03** `flag:` and `give:` actions.
- [~] **M5-04** OnGUI `DialogueUI`.
- [~] **M5-05** Sample NPC (`harbor_vendor.json`).
- [~] **M5-06** `requiresFlag`/`elseNext` branching.
- [~] **M5-07** Fix post-duel text logic (persistent `beat_<id>` flag shows win text after a later loss). Use a transient `last_duel_result` value or per-duel flags (R-05).
- [ ] **M5-08** Add more conditions: `requiresItem`, `requiresMoney`, `requiresNotFlag`, comparisons.
- [ ] **M5-09** Typewriter text, skip, portraits, speaker name box (uGUI).
- [ ] **M5-10** Localization-ready strings (string table keys instead of inline text).
- [ ] **M5-11** Dialogue validator tool: checks dangling `next`, unreachable nodes, unknown actions, missing flags.
- [ ] **M5-12** Cutscene commands: move NPC, fade, wait, set camera. *Gate:* a scripted intro plays.

### M6 — Collection, shop, deck editor
- [~] **M6-01** `SaveData` (money, collection, flags) + JSON persistence.
- [~] **M6-02** `ShopService` buy/sell with stock and flag gating.
- [~] **M6-03** `ShopUI` (OnGUI) with card names from the cdb.
- [~] **M6-04** `DeckBuilder.FromCollection` (3-copy cap, 40–60 main, ≤ 15 extra).
- [~] **M6-05** (partial) Starter flow — **missing:** nothing grants the player any cards, so the first duel will always say "need 40 cards". Add a starter-set grant (e.g. dialogue `give:` or a "starter deck" action).
- [~] **M6-06** Real deck editor: collection browser, search/filter (type, attribute, level, text), add/remove, save multiple decks.
- [~] **M6-07** Deck validation: copy limits, banlist (optional LFLIST), min/max sizes, extra deck rules. Show errors in the editor.
- [~] **M6-08** Persist the chosen deck (`SaveData.deck`) and make duels use it (currently ignored).
- [ ] **M6-09** Booster packs/random rewards with seeded RNG and a pack-opening screen.
- [ ] **M6-10** Shop restock/stock persistence across sessions (stock is currently in-memory only).
- [ ] **M6-11** Card info popup in the shop (full effect text, art).
- [~] **M6-12** Collection screen (owned/total, rarity-free by design unless added).
- [ ] **M6-13** Economy balancing pass with spreadsheet; log values in §11. *Gate:* new save → buy → deck → win → upgrade works end to end.

### M7 — Content: city, story, opponents
- [~] **M7-01** Story outline (≤ 1 page): premise, 5 beats, final opponent. Original characters only.
- [ ] **M7-02** Character bible: name, role, look, voice, deck archetype.
- [~] **M7-03** Map plans for 4 districts (graph of exits, NPC placements).
- [~] **M7-04** Build maps 3–4 (Market Arcade, Old Lighthouse).
- [ ] **M7-05** Author ≥ 8 NPC dialogue graphs (idle, quest, post-duel).
- [~] **M7-06** Opponent #1 data (`ines`) — sample only.
- [ ] **M7-07** Opponents #2–#5: pick WindBot decks that exist in the user's WindBot build; record the deck file names.
- [ ] **M7-08** Per-opponent difficulty tuning (WindBot `Hand`/`Dialog`/deck choice; optional LP handicap).
- [~] **M7-09** Story flags map (table of flags → what they unlock) in this file.
- [ ] **M7-10** Quests/side tasks (≥ 3).
- [ ] **M7-11** Original art direction doc (palette, sprite size, tile size).
- [ ] **M7-12** Original sprites/tilesets/portraits (placeholder acceptable; tracked).
- [ ] **M7-13** Original music/SFX plan; list required cues.
- [ ] **M7-14** Tutorial opponent + guided first duel.
- [~] **M7-15** Final opponent + ending scene.
- [~] **M7-16** Sample shop (`harbor_stall.json`) — confirm each card code exists in the user's cdb.

### M8 — Save, settings, audio, polish
- [~] **M8-01** Save write on shop/duel completion (`SaveData.Save`).
- [~] **M8-02** New Game / Load Game / Options. Single save with replacement confirmation. PlayMode verification pending.
- [ ] **M8-03** Save position + map, not just inventory/flags.
- [~] **M8-04** Verify `Dictionary<uint,int>` and `HashSet<string>` JSON round-trip (R-06); add a save-version field + migration. *Note 2026-12-18:* the round-trip is now verified by `SaveSerializationTests` (passes in Unity); the save-version field and migration are still missing.
- [~] **M8-05** Master volume and fullscreen implemented. Full settings scope includes volume, resolution, fullscreen, text speed, duel animation speed, key rebinding.
- [ ] **M8-06** Audio manager: music crossfade, SFX bus, duel cues.
- [ ] **M8-07** Autosave and crash-safe writes (write temp, then replace).
- [~] **M8-08** Error-reporting path for failed duels (see M2-17) — partly exists as `Failed` event.
- [ ] **M8-09** Loading screens and async scene loads.
- [ ] **M8-10** Accessibility: font scaling, colorblind-safe zone highlights, controller-only play.
- [ ] **M8-11** Screen shake/particles/juice pass (optional).
- [ ] **M8-12** Credits screen with all third-party licenses (§10).

### M9 — QA, tests, packaging, licensing
- [ ] **M9-01** EditMode tests: `DuelProtocol` parsers against captured real message bytes (record real logs from M1/M2 as fixtures).
- [ ] **M9-02** EditMode tests: `DuelState.Apply` sequences (draw, summon, set, flip, swap, overlay).
- [ ] **M9-03** EditMode tests: `ShopService`, `SaveData`, `DeckBuilder`, dialogue validator.
- [ ] **M9-04** PlayMode smoke test: boot → talk → buy → duel → save. *Note 2026-12-18:* `OverworldIntegrationTests` now boots the harbor, talks to Ines, buys a card, opens the duel screen and crosses into Cranes Row (passes). Completing a duel through the UI and the save leg are still open.
- [ ] **M9-05** Duel soak/regression bot-vs-bot or scripted-human run in CI-like batch mode.
- [ ] **M9-06** Windows standalone build (IL2CPP or Mono); verify native plugin paths and StreamingAssets (WindBot + cdb + scripts) in the build.
- [ ] **M9-07** Verify the WindBot child process is always killed on quit/crash (no zombie processes).
- [ ] **M9-08** Antivirus/SmartScreen notes for the bundled executables.
- [ ] **M9-09** License audit: AGPL-3.0 implications of distributing `ocgcore`; source-offer plan; WindBot and card-script licenses; asset licenses. Record in §10.
- [ ] **M9-10** Performance targets: 60 fps in duel and overworld on a mid-range PC; memory budget.
- [ ] **M9-11** Bug bash and fix list; update §9.
- [ ] **M9-12** Release candidate tag, changelog, README final.

---

## 9. Known issues and risks (keep current)

Playtest the MainDebug GUI and native duel cleanup inside Unity. Episode jumps reset selected-machine progress only and retain optional replay unlocks.

The liner room and lower-deck scene share an interior. The art assumes current actor slots and cue IDs. Recheck before changing the imported cast.

LK evidence tags are lexical candidates. Source labels, wiki links and dialogue splitting require editorial review. Verify anchor indexes after reimports.

Generated maps share theme layouts. Minor roles use generated sprites. Review inferred staging and rebuild after script changes.

[~] Session 40. Unity PlayMode pending for Memory Duels and Episode 2. Later catalog winners and decks remain provisional. Legacy in-progress Episode 2 restarts at school.

- Outside story and all eight machine routes need Unity PlayMode verification. Machines 2-8 still reuse encounters. Machine 1 has provisional match and deck data. See STORY_DESIGN.md section 8.

| ID | Severity | Issue | Where | Plan |
|---|---|---|---|---|
| R-WALK | Low | Walk cycle awaits in-engine review | NicoWalk | Check four directions, collisions, foot alignment and idle with both input methods. |
| R-PLAY | Medium | Presentation pacing requires in-game verification | DuelPlayback and SacredDuelScreen | Check timing, chained plays and prompts in Unity. |
| R-LUA | High | Shared Lua initialization pending native confirmation | OcgBridgeTests.ToonWorldActivatesOnTurnOne | Verify from hand and after setting, then replay WindBot tests for both seats. |
| R-NICO | Medium | Native personal deck uses WindBot BE2025 in place of incompatible Harbor opponents. The boss gate checks returned memories at victory without changing native LP. | GameBootstrapper | Verify consecutive campaign duels and save migration in Unity. |
| R-COURT | Medium | Sun Court layouts await Play Mode validation | DuelDebugView and SacredDuelScreen | Check zone clicks, hover previews, card concealment and scaling. |
| R-13 | High | Built-in card changes await Unity compilation and PlayMode verification. Imported effect scripts remain catalogue-only. Some targets are automatically chosen and triggered effects can still resolve inside an existing chain. | Sacred/DuelEngine.cs | Run CardEffectTests, verify prompts and integrate a validated script runtime separately. |
| R-02 | **High** | `OcgNative` layouts/signatures were written without re-checking the header in-session; wrong layout = crash or silent garbage. | `OcgNative.cs` | M1-02 |
| R-03 | High | Shutdown now joins both workers before native disposal. Test Play Mode stop while waiting and during native processing. | `DuelSession.Dispose`, `YgoProLoopbackHost` | M2-18 pending runtime verification |
| R-04 | High | Auto-declining sum/counter/sort/announce-card prompts (-1) can cause infinite `MSG_RETRY` loops or stalls. | `DuelDebugView.Update` | M2-10..13, M2-14 |
| R-05 | Med | `beat_<id>` flag persists; later losses show the win line. | `harbor_vendor.json`, `WorldController` | M5-07 |
| R-07 | Med | Only `MSG_DRAW` is masked; other messages leak hidden info to the bot (e.g. face-down cards, hand moves). | `YgoProLoopbackHost.MaskForPlayer` | M2-16 |
| R-08 | Med | `ServerHandshake` constant and `HostInfo` layout were written from reading WindBot; unconfirmed in a live handshake. | `YgoProLoopbackHost` | M1-04 |
| R-09 | Med | `MSG_START` seat byte for the bot is a best reading of WindBot's logic. | `SendGameMsgToBot` | M1-06 |
| R-10 | Med | `WindBotLauncher` argument names not re-verified. | `WindBotLauncher.cs` | M0-10 |
| R-11 | Med | No starter cards are granted, so the first duel is blocked by the 40-card rule. | `DeckBuilder`, dialogue | M6-05 |
| R-12 | Low | `SaveData.deck` is never used. | `SaveData`, `DeckBuilder` | M6-08 |
| R-13 | Low | Shop stock tracking is in-memory only. | `ShopService` | M6-10 |
| R-14 | Low | `ParseDeck` ignores the side deck. | `YgoProLoopbackHost.ParseDeck` | M2 |
| R-15 | Low | Sample card codes in `harbor_stall.json` unverified against the user's cdb. | data | M7-16 |
| R-16 | Low | `OcgDuel.ReadCard` allocates a new setcode buffer on every call (freed only on dispose). | `OcgDuel.cs` | cache per code |
| R-17 | Low | `MapExit.PendingSpawn` is set but never consumed. | `Npc.cs` | M4-08 |
| R-18 | Low | OnGUI screens are placeholder quality. | `World/*`, `DuelDebugView` | M3, M5-09 |
| R-19 | Low | System strings (id < 10000) are not loaded; prompts show `[system string N]`. | `CdbCardSource.Describe` | load `strings.conf` |
| R-20 | Low | The overworld wiring now runs in automated tests (dialogue, shop, district swap, duel-screen start), but real walking/collision and the on-screen layout have never been observed. | `Overworld/*` | have a person play in Unity; log layout issues |
| R-21 | Med | A dialogue paused by `duel:` never resumes: the duel replaces the screen, so the `after_duel` line is skipped. | `OverworldScreen.StartDuel` | keep the pending dialogue node in `OverworldState` and replay it on return (M5-07) |
| R-22 | Low | Overworld interaction is keyboard-only; clicking an NPC does nothing. | `OverworldScreen` | add a pointer path or an `EventTrigger` on the NPC images |
| R-23 | Low | District textures are cached for the whole session (~15 MB each). | `MapArt.Cache` | acceptable for two districts; unload on demand if more are added |
| R-24 | Low | The AI now walks its phases and plays cards, but it never sets monsters/spells face-down, never changes battle positions and only chains traps on the duel screen's simple "use a trap" policy. | `DuelAi.cs`, `SacredDuelScreen.ChooseAiResponse` | improve in a later AI pass; difficulty tuning |
| R-25 | Med | Episode opponents and "story decks" are approximations (rotating rosters mapped to existing codex presets); real anime deck lists are not bundled. Protagonist portraits reuse existing original art. | `GenerateEpisodes.py`, `Simulation.cs`, `Resources/Crown/Actors` | agreed approximation for this pass; replace with real art/lists if supplied |
| R-26 | Med | The 4×2 machine grid, 9-episode paging and 1,215-episode progression have only been checked by compile/tests and static checks, never seen in Unity play. | `CrownCampaign.cs`, `Episodes.txt` | manual Play Mode review; check button overlap and page navigation |
| R-27 | High | Machines 2–8 still open the old episode-select list, not full walkable RPGs. The user explicitly wants eight complete RPGs. | `CrownCampaign.cs`, `Simulation.cs` | convert one series world at a time using the machine-1 pattern; keep Sorn gated on eight |
| R-28 | Med | The Yugi world has been compiled and unit-tested but never played by a human; sprite scale, camera, collision, exits and dialogue flow need review. | `YugiWorldScreen.cs`, `HarborMap.cs` | manual Play Mode walkthrough |

### Resolved
- 2026-12-17 (Session 1): draw-masking read the card count as one byte instead of u32 at offset 2 → fixed.
- 2026-12-17 (Session 1): `DuelState` treated monster/spell zones as shifting lists instead of fixed slots → rewritten.
- 2026-12-17 (Session 1): host never started the bot-response reader thread; extra-deck cards from WindBot's deck went into the main deck → fixed.
- 2026-12-17 (Session 1): claim that attack-target selection was a separate missing prompt was wrong — the core uses the normal select-card prompt, already handled.
- 2026-12-18 (Session 5): R-01 "nothing compiled or run" → the project compiles in Unity 2022.3.55f1 with 0 errors and the PlayMode suite runs (see §12 row 5).
- 2026-12-18 (Session 5): R-06 save JSON round-trip for `Dictionary<uint,int>`, `HashSet<string>` and `List<uint>` → verified by `SaveSerializationTests` (passes in Unity). The save-version field + migration remain in M8-04.
- 2026-12-18 (Session 5): `DuelAi.Plan` never advanced phases, so the AI stayed in Standby, never summoned or attacked and lost only by deck-out (found by `DuelEngineSoakTests`). It now advances Standby→Main1 and Main1→Battle like a player; the soak test sees real attacks and LP-damage wins.

---

Last Crossing risk: shared roster wins can bypass story gates. Verify quest HUD fit and duel returns in Unity.

Session 6 supersedes R-11/R-12 for SacredRpg: Boot already seeds a deck and BuildMainDeck reads it. Empty decks now keep purchases. R-21: reopen current graph on a win only. R-24: phase changes retained, setting and position choices added. M6-06 single active deck only. M6-07 no banlist. M8-04 v1 migration written. All require Unity verification. Older issue descriptions above are historical.

## 10. Third-party components and licenses

| Component | Use | License | Status |
|---|---|---|---|
| `ocgcore` (edo9300/ygopro-core) | duel rules (native) | AGPL-3.0 | built by user; audit in M9-09 |
| WindBot (ProjectIgnis/windbot) | AI opponents (child process) | check repo | audit in M9-09 |
| ProjectIgnis CardScripts / `cards.cdb` | card behavior/data | check repo | user-supplied, not committed |
| sqlite-net `SQLite.cs` | cdb reading | MIT | vendored in `ThirdParty/` |
| Newtonsoft.Json (Unity package) | JSON | MIT | via `Packages/manifest.json` |
| Unity packages (URP, Input System, 2D, uGUI) | engine | Unity terms | via manifest |

Add every new dependency here with its license and where it is used.

---

## 11. Decision log (append only)

| Date | Decision | Reason / evidence |
| 2026-12-21 | Only lead duels are playable in story. Side matches unlock immediately and persist. | User Episode 2 brief. Reverse requires a forward win per matchup. |
|---|---|---|
| 2026-12-17 | Make an **original game** (name, characters, text, art), not a copy of any commercial title. | Content/IP safety; user chose original placeholder content. |
| 2026-12-17 | WindBot connects via a **local loopback YGOPro-protocol host**; WindBot stays unmodified. | WindBot speaks the network protocol and does not call ocgcore directly; user chose this option. |
| 2026-12-17 | Unity **6 LTS, 2D URP**. | User choice. |
| 2026-12-17 | Human is seat 0 and goes first; no RPS for now. | Simplicity; revisit in M2-15. |
| 2026-12-17 | Immediate-mode GUI for all early screens. | No scene/prefab authoring possible in the sandbox; replaced in M3/M5. |
| 2026-12-17 | Shops and opponents are JSON in `StreamingAssets`, not ScriptableObject assets. | Editable without Unity; `ShopInventory.FromJson` builds them at runtime. |
| 2026-12-17 | Decks are auto-built from the collection until the deck editor exists (M6). | Unblocks the loop early. |
| 2026-12-18 | The **overworld is the entry screen**: the bootstrapper opens the harbor, not the main menu. | The user asked that playing the game shows a top-down harbor rather than a menu. The menu stays reachable (Esc → Main Menu). |
| 2026-12-18 | Districts are **ASCII tile grids painted into one texture** (`MapArt`), not Unity tilemaps. | No tilemap/sprite assets can be authored in the sandbox; one procedural texture keeps the district in a single draw call and needs no importer. |
| 2026-12-18 | Overworld input uses the **legacy `UnityEngine.Input`** class (WASD/arrows, E, Esc, 1-4). | `activeInputHandler` is `Both`, so this works; an InputActionAsset was dropped (M4-06) until gamepad support is wanted. |
| 2026-12-18 | District changes are an **in-place map swap with a fade**, not a scene load. | One scene, one bootstrapper; avoids scene authoring and the `World` duplicate problem. |
| 2026-12-18 | The overworld shop uses `StreamingAssets/Sacred/shop.json` and the Sacred codex. | The WindBot `cards.cdb` is not shipped, so `Data/shops/harbor_stall.json` (YGOPro codes) cannot be resolved to names here. |
| 2026-12-18 | Overworld duels start `SacredRpg` opponents (`ines`, `ro`) and return to the overworld afterwards. | The ocgcore/WindBot duel path is dormant (no `libocgcore`, no `cards.cdb`). |
| 2026-12-18 | **No ripped sprites.** The user pointed at spriters-resource.com (Konami/Nintendo GBA rips); the art was instead **generated from code into original PNGs** (`Assets/Resources/Sprites`) and loaded by `SpriteLibrary`. | §14.5 forbids copyrighted third-party content, the repo is public, and the sandbox cannot fetch the image files anyway. Generated art is original by construction. |
| 2026-12-18 | Art is wired into the **duel field backdrop, both duelist portraits, hand card art, the overworld dialogue speaker portrait and the RPG roster portraits**. | Makes the generated art visible on the screens the player actually sees, without changing the existing layout logic. |
| 2026-12-18 | Verification is **automated with Unity Test Framework PlayMode tests** (`Assets/Tests/PlayMode`) instead of manual play. | The agent cannot see the screen, but this machine has Unity 2022.3.55f1, so the real engine can boot the game and assert on it. Layout and feel still need a human. |
| 2026-12-18 | `DuelAi` **owns phase advancement** (Standby→Main1, then Main1→Battle) inside its planned queue. | The duel screen never advanced phases for the AI, so every AI summon/spell/attack was rejected by the phase checks. The queue mirrors the human's Next Phase button. |
| 2026-12-19 | Card-granting debug access lives in a **separate scene** `Assets/Scenes/MainDebug.unity` (a copy of Main plus a `DeckDebugMode` component) instead of Main. All debug code is in `Assets/Scripts/Debug/`, and the `LocalLibrary` hooks are marked `DEBUG:`. | The user asked for a debug way to grant any card from the F8 deck menu that is easy to remove once the game is complete. Keeping it out of Main means normal play is untouched; removal is deleting one scene + one folder and the marked lines. |
| 2026-12-19 | Full TCG/OCG card support goes through the **real `ocgcore`** (the `Duel/` bridge), not the hand-written Sacred engine. `ocgcore`, `cards.cdb`, card scripts and WindBot are built/downloaded locally into gitignored folders. | 13,000+ cards with bespoke rulings cannot be re-implemented reliably by hand; `ocgcore` plus ProjectIgnis scripts is the same stack EDOPro uses. The project rules require card data to stay out of the repo, so everything lives under ignored paths (`Local/`, `Assets/Plugins/`, `Assets/StreamingAssets/WindBot|CardScripts/`). |
| 2026-12-19 | The game boots to the **main menu** again (Continue/Load, New Game, Pegasus duel, standalone modes), superseding the 2026-12-18 "overworld is the entry screen" decision. | The user asked for a New Game / Load Game choice on every run of Main and MainDebug; Continue still resumes the campaign from the save. |
| 2026-12-20 | **Override §2.3 / §14**: the eight simulation machines use the real Yu-Gi-Oh anime series, protagonists and full episode catalog instead of original stand-ins. | The user explicitly chose "Override, use real anime" when asked about the conflict (§0.1.4: follow the user, then record the change). Scope set in the same exchange: all episodes playable, story decks approximated with existing codex presets, and **retheme machines only** — the nine-room Crown narrative (Luca/Gia, keepsakes, puzzles, crossings, Sorn) stays unchanged. |
| 2026-12-21 | **Superseded the episode-list approach.** A machine must drop the player into a full playable RPG where they *are* the protagonist and walk around living the anime; picking "Episode N" and duelling is not the game. | The user rejected the 1,215-row episode menu outright: "This isn't a select episode 1 and duel then select episode 2 then duel. I'm talking about 8 full RPG's in one RPG." Machine 1 is now a walkable Yugi world (classroom → Joey → Kaiba overhears → walk to Grandpa's shop); the other seven machines still use the old list until converted. |
| 2026-12-21 | **LK standard**: machine-1 episode content (3+) is sourced from the Yu-Gi-Oh Abridged wiki transcripts, applied by anime-episode numbering (an Abridged episode anchors at the first anime episode it parodies). | User instruction: "This website gives full transcripts for Yugioh the abriged series... apply the dialogue and plot to the scenes instead of assuming. Do this for all seasons... This will be known as the LK standard." Anime numbering keeps the existing continuity locks (Rebecca in 41), the Matches.txt catalog and the hand-authored episodes 1, 2, 41 and 42 consistent. |
| 2026-12-21 | Author the series worlds in **RPG Maker MZ** (the installed tool, not MV) and export tiles/sprites/maps into Unity; use Wikipedia episode titles to write **original** RPG event scripts rather than downloading copyrighted transcripts. | User asked to use their RPG Maker install "as much as possible" and to find a script for every episode. Web search was unavailable (402); Wikipedia was reachable via webfetch. Only factual titles were kept (CC BY-SA, attribution recorded); all RPG dialogue is newly written. |

---

2026-12-18: Prioritize original story over M0. Reuse the existing custom duel engine and original art.

2026-12-18: Rebased source patch onto 4af7292. Keep the native path dormant. Use local data only, no Lua execution.

2026-12-21: STORY_DESIGN.md guides the RPG rebuild. Remove standalone shortcuts from both title menus. Reserve Duel Harbour for future versus multiplayer. Keep shared duel code for campaign use.

2026-12-21: New Game and Load Game enter Duel World. Keep the CrownCampaign component name for Unity compatibility. Save invitationLine, parkX/Y and machineMap/X/Y. Use the existing family and backdrops for the first draft. Episode lists retired.

2026-12-21: Every unique machine clear requires one outside victory. The tournament and a bakery epilogue replace the direct Sorn shortcut. SaveData.visits keeps map and scene per machine. Simulation.Migrate reconciles legacy series flags. Use the broadcast episode numbers and original dialogue.

2026-12-21: Keep the outside story entirely out of all eight machine worlds. Only completion flags advance the outside narrative. Retire machine clues and inserted story lines. Use Solomon Moto in Machine 1 and the RPG Maker source.

## 12. Session log (append only — newest at the bottom)

| # | Date | Agent / model | Goal | What changed | Verified (and how) | NOT verified / handoff |
|---|---|---|---|---|---|---|
| 1 | 2026-12-17 | Claude Sonnet 5.5 (cloud sandbox, no Unity) | Scaffold project: overworld, dialogue, shop, ocgcore bridge, WindBot host, duel prompts, state mirror, battle, world wiring | Created the whole repo (see §5.1): ~35–43 files, ~7.6k lines; sample data; README; this file. Fixed bugs listed under §9 Resolved. | JSON files parsed with Python. Message layouts read from ygopro-core / windbot source. Nothing compiled or executed. | **Everything runtime.** Start at M0/M1. Highest-risk items: R-02 (native struct layouts), R-08/R-09 (handshake), ZoneBit layout, MSG_START seat byte. |

| 2 | 2026-12-18 | Arena agent (Linux sandbox, no Unity) | Build a top-down harbor overworld that the game opens into, per the user's reference image and "overworld" answer | Added `Assets/Scripts/Overworld/` (`HarborMap.cs` ASCII districts + NPCs + exits + persisted position, `MapArt.cs` procedural district/character textures, `OverworldScreen.cs` viewport/camera/movement/dialogue/shop/pause). Added `Dialogue/old_ferryman.json` and `Dialogue/cranes_ro.json`. `GameBootstrapper` now opens `ShowOverworld()` on play and `StartSacredRpgDuel` can return to the overworld; `SaveData` gained `mapId`/`posX`/`posY`; the main-menu "Enter the Harbor" button opens the overworld. Added `.meta` files, README and this log. | All new C# parsed with tree-sitter (0 errors); both districts validated as 40×24 grids of known tile characters; every JSON file parsed; 71 `.meta` files with no duplicate GUIDs and none missing; all `game.*`, `UIFactory.*`, `SacredRpg.*`, `ShopService.*`, `SaveData.*` and `DialogueGraph.*` calls cross-checked against their definitions in the repo. | **Nothing compiled or run** — no Unity and no .NET SDK in the sandbox. Layout coordinates were computed by hand (panel children use panel-local units) and are the most likely thing to look wrong on first open. See R-20…R-23. |
| 3 | 2026-12-18 | Arena agent (Linux sandbox, no Unity) | Replace the flat-colour UI with real art, after the user asked for sprites from a ripped-sprite site | Generated **original** PNGs with a Python/Pillow script: 6 portraits (192²), 40 card arts (128²) and a 1600×900 duel-field backdrop, under `Assets/Resources/Sprites`. Added `Assets/Scripts/UI/SpriteLibrary.cs` (`Resources.Load` + cache, null-safe). Wired art into `SacredDuelScreen` (field backdrop, opponent/player portraits, card art in the hand), `OverworldScreen` (dialogue speaker portrait, dialogue box re-laid out) and `SacredRpgScreen` (roster portraits). README and this log updated. | All touched C# parsed with tree-sitter (0 errors); every PNG opened and checked for size/colour count; `SpriteLibrary` calls cross-checked; `CardDef.id` confirmed. | **Nothing compiled or run.** Unity must import the new PNGs and generate their `.meta` files on first open; `SpriteLibrary` returns null until then, and the UI falls back to flat colour. Portrait keys and dialogue speaker names are matched by substring. |

---

| 4 | 2026-12-18 | Codex | Connect the four districts with an original campaign | Two new districts, HUD, five graphs | Static route and graph checks only | Unity unavailable |
| 5 | 2026-12-18 | SubQ Savant 1.4 (OpenCode, Windows PC, Unity 2022.3.55f1 installed) | Compile the project for real and verify the Last Crossing campaign in automated PlayMode tests; fix what fails | Added `Assets/Tests/PlayMode/` (`NeonHarbor.Tests.asmdef` + 5 test files covering maps, campaign graphs, save JSON, shop/overworld integration and AI-vs-AI duels). Fixed `DuelAi.Plan` to advance phases. Added a test-only `SaveData.PathOverride` so test runs write `save.test.json`, never the player's save. README gained a Tests section. | Unity 2022.3.55f1 batchmode: project imported with **0 compile errors**; **34/34 PlayMode tests pass** on the final two runs (`-runTests -testPlatform PlayMode`, results at `%TEMP%\opencode\test_results2.xml` / `test_results3.xml`). The first run failed the soak test with "the AI never declared an attack in any duel" (0 attacks), which the DuelAi fix resolved. The user's `save.json` md5 was unchanged after the final run. | Manual play, on-screen layout/feel, a full duel driven through the UI, save-version migration (M8-04), and R-21 (dialogue after a duel). |

| 6 | 2026-12-18 | Codex | Integrate Night Watch and local deck editor on 4af7292, address R-21 and save migration | F8, importer, save v1, win return, AI and four PlayMode tests | TestImport.py (20,001 synthetic unique entries), check.py, validate.py passed | Unity unavailable |

| 7 | 2026-12-18 | Codex | External staging directory | ImportCards.py defaults to Downloads/yugioh-cards-staging. F8 and hand art read ID images. Lua presence only. | TestImport.py, check.py, validate.py passed | Windows files and Unity unavailable |

| 8 | 2026-12-18 | Codex | Project-relative import | ImportCards.bat scans Assets/Cards, then Assests/Cards, then Downloads staging. Unity reads the matched local-library.json and ID images. | TestImport.py including both folder names and failure recovery, check.py and validate.py passed | Unity, real collection and Lua execution unverified |

| 9 | 2026-12-18 | Codex | Make Crown of Memory the default campaign | 9 rooms, 39 encounters, 13 duels, journal, collectibles, shop, save progress, rematches, Concordance rule, legacy menu | CheckCrown.py, check.py and validate.py passed | Unity compilation, PlayMode, balance and presentation unverified |

| 10 | 2026-12-18 | Codex | Six simulation machines, deck selection and Sorn gate | Original episodes under Crown/Episodes.txt, zero-based crown.sim.* completion flags, simPoints and simMachine. Keep episode order stable. No prologue duel with Sorn. | CheckCrown.py and check.py passed. SimulationTests added but not run | Unity unavailable |

| 11 | 2026-12-19 | SubQ Savant 1.4 (OpenCode, Windows PC, Unity 2022.3.55f1 installed) | Add a removable debug scene that can grant any card from the F8 deck menu | New `Assets/Scripts/Debug/` (`DeckDebugAccess` static switch + `DeckDebugMode` component) and `Assets/Scenes/MainDebug.unity` (exact copy of Main plus a "Deck Debug Mode" object). `LocalLibrary` hooks, each marked `DEBUG:`: every card addable to 3 copies, "Add copy" grants missing collection copies, extra "Grant 3 copies" button, Owned filter shows everything, header shows `[DEBUG]`. README documents the scene and removal steps. | The user's open Unity 2022.3.55f1 editor imported the new scripts and scene and recompiled with **no compile errors** (Editor.log: two synchronous recompiles, no `error CS`; MainDebug imported). Diff of Main vs MainDebug: only the appended debug object. | The F8 grant flow itself was not played (no PlayMode run of MainDebug). Manual check: open MainDebug, press Play, F8, add an unowned card, save, confirm it is in the collection. |

| 12 | 2026-12-19 | Codex | Debug grants and searchable binder | 32 pockets, stored vs borrowed copies, catalogue-only grants, namespaced IDs, protected saves, F8 during intro, scene lifecycle | Static binder checks, CheckCrown and TestImport passed; BinderTests added | Unity unavailable |

| 13 | 2026-12-19 | Codex | Audit built-in effects | Chain negation, activation costs and conditions, monster actions, discard choice, trap timing, equip cleanup, AI and 24 PlayMode cases | Static review of 42 cards and 32 effect definitions. check.py, CheckCrown.py, validate.py and TestImport.py passed | Unity and C# compiler unavailable. Local card archive absent. See R-13. |

| 14 | 2026-12-19 | SubQ Savant 1.4 (OpenCode, Windows PC, Unity 2022.3.55f1) | Audit every Sacred card effect and wire up the ocgcore path so the full TCG/OCG card pool can run | **Sacred fixes:** monster ignition effects are no longer offered as chain links; the hand quick-play chain filter is effect-specific; `ChangePosition` log fixed; the deck is shuffled after a search; a monster that changed position cannot attack; the end-phase hand limit now prompts for the discard; the soak test resolves mandatory discard prompts. CardEffectTests gained cases for Neon Sprite, Neon Leviathan, Breakwater Relay, pendulum summon + Oracle draw, piercing battle, direct attack, tribute summon, trap set-turn timing, ignition non-chainability, position-change attack lock and the hand-limit prompt; the art test now skips locally imported cards. **ocgcore:** built `ocgcore.dll` from edo9300/ygopro-core (meson + VS2019 MSVC) and WindBot from ProjectIgnis/windbot (MSBuild x86); `cards.cdb` from BabelCDB and scripts from CardScripts in gitignored folders; verified OcgNative/OcgDuel against `ocgapi.h`/`ocgapi_types.h`/`ocgapi_constants.h`; fixed prompt routing (a select message goes only to the seat it addresses), synthesized the missing `MSG_START` per seat, unblocked and joined the duel thread in Dispose, default scripts folder is StreamingAssets/CardScripts, WindBot console is captured to windbot.log; added `OcgBridgeTests`. | Unity 2022.3.55f1 PlayMode: **80/80 tests pass** (baseline before this session: 67/68). `OcgBridgeTests` plays a complete duel against WindBot to `MSG_WIN` with 0 retries (72 turns, bot decked out; the WindBot log shows deck load, summons, direct attacks and damage). Protocol ids/framing checked against WindBot's `StocMessage`/`CtosMessage`/`BinaryClient`, message layouts against ocgcore's `playerop.cpp`/`processor.cpp` writers. | Manual play of the duel UI; WindBot AI strength (it decked out against a passive human); individual card scripts are not exercised one by one. |

| 15 | 2026-12-19 | SubQ Savant 1.4 (OpenCode) | Use Starter Deck: Pegasus as the ocgcore starting deck | `Assets/StreamingAssets/Data/StarterDeckPegasus.ydk` (official 50-card TCG-NA SDP list, stored as passcodes; each name mapped through cards.cdb), `DeckListFile` loader, `WorldController` falls back to it when the collection has no legal deck, `DuelDebugView.Begin` defaults to it when no deck is supplied, `OcgBridgeTests.StarterDeckPegasusPresetIsComplete` checks all 50 codes resolve. | Mapping script over cards.cdb: 50/50 names found, all unique ids. Full PlayMode suite **81/81 passed**, including `StarterDeckPegasusPresetIsComplete` and the OcgBridge duel against WindBot. | Manual check of the duel UI. |

| 16 | 2026-12-19 | SubQ Savant 1.4 (OpenCode) | Add a New Game / Load Game choice at startup and a direct Pegasus-duel entry | `GameBootstrapper` now opens `MainMenuUI` on boot (Main and MainDebug alike) instead of dropping into the campaign. `MainMenuUI` gained Continue (disabled when no save exists), a two-step New Game, and "Duel with Starter Deck: Pegasus" (ocgcore duel, EventSystem disabled while it runs). `SaveData` gained `Exists` and `ResetForNewGame`; New Game resets Crown/simulation/money/collection/deck/flags/overworld position, reseeds via `SacredRpg.EnsureSave`, clears the Crown arrival message and restarts the campaign. `OverworldIntegrationTests` now asserts the menu is the boot screen. Also fixed the local WindBot layout: the earlier move merged into the case-insensitive `Local/windbot` clone, so the runtime now lives at `Local/WindBotRuntime`. | Full PlayMode suite **81/81 passed** (OcgBridge duel vs WindBot playing the Pegasus preset on the human side, 0 retries); batchmode compile after the final edit: **0 errors**. | Clicking through the new menu buttons and the Pegasus duel by hand. |

| 17 | 2026-12-19 | Codex | Redesign both duel fields | Sun Court art, native field with selectable zones and card inspection, campaign slots and HUD | check.py, validate.py, CheckCrown.py and zone geometry passed | No Unity available. Verify input, local artwork and display scaling in Play Mode. |

| 18 | 2026-12-19 | Codex | Make Pegasus Nico’s starter and retire the shortcut | Seed the 50-card list once, migrate untouched starters, preserve edited decks, route personal Pegasus decks through ocgcore. Story loans remain separate. | Static list and routing checks plus check.py, validate.py, CheckCrown.py and TestImport.py passed. Three PlayMode cases added. | Unity unavailable. Native campaign uses BE2025 and requires memories returned before victory against Sorn. |

| 19 | 2026-12-19 | Codex | Nico directional walk sheet and animation | NicoWalk child with 8 legacy clips sampled by actual distance. Mirrored side profile and corrected front step. Optional editable clips via Neon Harbor menu. | check.py, validate.py, CheckCrown.py and nine-frame geometry passed. Six PlayMode cases added. | Unity unavailable. Verify walk cadence and stance transitions in Play Mode. |

| 20 | 2026-12-19 | Codex | Straighten native hands and hide the first room marker | Fixed horizontal rows, first keepsake now hinted in journal | Geometry checks for 1–60 cards, check.py, validate.py and CheckCrown.py passed | Unity unavailable |

| 21 | 2026-12-19 | Codex | Card commands, opening throw and clean shutdown | Seat-aware WindBot sessions, slot-based actions, card text, both opening flows and completed queue handling | Project checks passed. Added PlayMode coverage for both seats, throw results, matching and shutdown. | Unity and WindBot unavailable here. Verify Play Mode teardown and both seats locally. |

| 22 | 2026-12-20 | Codex | Face-down visibility and fresh opening shuffles | Handle MSG_SET and flip codes, keep defense cards centered, shuffle both native main deck copies and refresh Sacred seeds. Protocol checked against edo9300/ygopro-core operations.cpp and ocgapi_constants.h. | check.py, validate.py, CheckCrown.py and TestImport.py passed. Six PlayMode cases added. | Unity unavailable. Check set rendering and opening hands locally. |

| 23 | 2026-12-20 | Codex | Restore native Lua spell activation | Load constant.lua then utility.lua before adding cards, resolve official scripts, report Lua failures. Checked edo9300/edopro gframe/game.cpp Game::SetupDuel, edo9300/ygopro-core interpreter.cpp and playerop.cpp, ProjectIgnis/CardScripts official/c15259703.lua and utility.lua. | Static startup order, check.py, validate.py, CheckCrown.py and TestImport.py passed. Added two Toon World native cases and script lookup test. | Unity, local CardScripts and ocgcore unavailable |

| 24 | 2026-12-20 | SubQ Savant 1.4 (OpenCode, Windows PC, Unity 2022.3.55f1) | Re-verify HEAD in Unity and fix the failures | `FolderScriptSource` now builds a lazy recursive index of `*.lua`, because the shared libraries pull in files kept in subfolders (`utility.lua` line 3000 loads `proc_unofficial.lua` from `unofficial/`). `OverworldIntegrationTests.DuelChoiceStartsTheDuelScreen` now forces the Sacred path with a non-Pegasus deck and restores the saved deck afterwards - a pure Pegasus/local deck is routed to the native overlay since commit 18, so the old expectation depended on the player's save. | Full PlayMode suite **104/104 passed** in Unity 2022.3.55f1. Before the fixes 6 tests failed: all native duel cases (`DuelAgainstWindBotReachesAnEnd`, `HumanGoingSecondReachesAnEnd`, `StopWhileWaitingForHuman`, `ToonWorldActivatesOnTurnOne` ×2) with "Missing Lua dependency proc_unofficial.lua", plus the overworld duel expectation. This is the first Unity run of rows 21-23. | Manual play of the native duel UI; the pasted `InvalidOperationException` could not be reproduced (its stack matches the pre-`9c74410` build). |

| 25 | 2026-12-20 | SubQ Savant 1.4 (OpenCode, Windows PC, Unity 2022.3.55f1) | Fix the face-down flip display and auto-pass empty chain prompts | `DuelState` now applies `MSG_FLIPSUMMONING` (card code + face-up position): the core flips a monster in place without `MSG_MOVE`/`MSG_POS_CHANGE` and sends an empty `MSG_FLIPSUMMONED`. `Prompt.CanOnlyPass` (an optional SELECT_CHAIN with zero chainable cards) makes `DuelDebugView` reply "don't chain" automatically, with a null guard if the duel ended in the same frame. Regression tests: `FlipSummonMessageTurnsTheCardFaceUp`, `OptionalChainWithNoCardsAutoPasses`. | Full PlayMode suite **106/106 passed** in Unity 2022.3.55f1; batchmode compile after the final guard edit: **0 errors**. The flip message layout was read from `operations.cpp` (FLIPSUMMONING writes code + loc_info; FLIPSUMMONED has no payload). | In-game feel of the auto-pass and the flip display by hand. |

| 26 | 2026-12-20 | SubQ Savant 1.4 (OpenCode, Windows PC, Unity 2022.3.55f1) | Give Gia the real Starter Deck: Tea Gardner list | `SacredOpponent.nativeDeck` added; Gia's `Rivals.txt` entry points at `Assets/Decks/Starter deck Tea Gardner.ydk`. In `StartCampaignDuel` an opponent with a native deck now forces the ocgcore path (using the Pegasus starter for the player if their own deck is not native-compatible), and `DuelDebugView`/`DuelSession`/`WindBotLauncher` pass the deck file to WindBot (`DeckFile=`), so Gia plays the Tea deck with WindBot as her AI. Her Sacred deck is unchanged for non-native paths. `GameBootstrapper.ResolveNativeDeck` accepts project-relative, Assets-relative, StreamingAssets or absolute paths. | Static review against WindBot's `Program.cs` (`DeckFile` config) and `Deck.Load` (rooted path support). The user's editor reported one compile error (CS0165 on `codes`) which was fixed by initializing it before the `&&`. Follow-up: `CrownCampaign.Duel` and `Simulation` rebuild opponents from the rival template and were not copying `nativeDeck`, so the Crown path never passed it (WindBot fell back to its own deck); both now propagate it. Second follow-up: the BE2025 executor only registers actions for its own cards, so with Tea's list it took no actions; native campaign duels now launch WindBot's generic executor ("Test" = DoEverythingExecutor). Standalone WindBot runs confirmed both the quoted path with spaces and the generic executor load. | PlayMode run pending (the user's Unity editor held the project); the Gia rematch itself still needs a human. Face her via Crown menu → Travel & practice (beat 1 is already cleared on the current save). |

| 27 | 2026-12-20 | SubQ Savant 1.4 (OpenCode) | Let the debug scene load any `Assets/Decks/*.ydk` as the player's deck | `DeckDebugAccess` gained `SelectedDeckFile`, `AvailableDecks`, `CycleDeck` and `ApplyOverride`; `LocalDuelPaths.DecksDir` resolves `Assets/Decks`; `DuelDebugView.Begin` applies the override before the Pegasus default; the F8 binder (bottom row) and the main menu (in place of the footer, debug scene only) cycle the picker. New test `DebugDeckPickerCyclesYdkFiles`. | Not yet compiled or run - the user's Unity editor held the project. | Run the PlayMode suite; in MainDebug pick a deck and start a native duel to confirm it loads. |

| 28 | 2026-12-20 | Codex | Animate plays and pace AI turns | Queue native presentation before prompts/results, move and reveal cards, show attacks, sequence Sacred AI actions and gate input during flights. MSG_CHAINING verified in edo9300/ygopro-core ocgapi_constants.h and processor.cpp. | check.py, validate.py, CheckCrown.py and TestImport.py passed. Added five DuelPlaybackTests cases. | Unity unavailable. Check Gia, both seats, set cards and response windows. |

| 29 | 2026-12-20 | Codex | Show piles, animated draws and combat stats | Both boards deal one card per flight, keep rival draws hidden, show Main, Extra (including Fusion), GY and banished stacks and label face-up monsters. Native stats refresh at core decision points with printed values as fallback. Test both seats, multi-draw, hidden banish, Link, defense position and ATK modifiers in Unity. Python checks passed. Unity unavailable here. |

| 30 | 2026-12-20 | Codex | Keep discards aligned with the native hand | Handle MSG_SHUFFLE_HAND, reconcile the human hand from OCGCore before decisions and resolve stale hand slots by code for both animation and removal. Test Graceful Charity with Castle Walls and Gryphon Wing, duplicate copies and both seats. Unity verification pending. |
| 31 | 2026-12-20 | Hy4 flash Free (OpenCode) | Change the plot: eight anime machines with every episode playable | `Simulation.cs`: variable per-machine counts (224/180/154/146/148/120/92/151), `crown.sim.<m>.<n>` flags, migration from the old flat six-machine flags, Sorn gate on eight clears. `CrownCampaign.cs`: eight machine names/hosts/presets/portraits, 4×2 machine grid, paginated episode list (9/page), Back to Nico, story-vs-my deck flow. `SaveData.ClearFlag`; generated `Episodes.txt` (1,215 duels) via new `GenerateEpisodes.py`; updated `CheckCrown.py`, `check.py` (utf8 read), README and four Simulation tests; fixed an off-by-one in `OcgBridgeTests.DebugDeckPickerCyclesYdkFiles`. | `CheckCrown.py`, `check.py`, `validate.py`, `TestImport.py` all pass. Unity 2022.3.55f1 batchmode compile in an isolated git worktree: 0 errors. Full PlayMode suite there: **121 tests, 115 passed, 0 failed, 6 skipped** (native-only). All four new SimulationTests pass. The user's editor held the main project, so the worktree was used. | On-screen layout/feel of the 4×2 grid and paging, a human playthrough of a machine, real anime art/deck lists. Opponent names and story decks are agreed approximations. R-25, R-26 filed. |
| 32 | 2026-12-21 | Hy4 flash Free (OpenCode) | Make machine 1 an actual RPG you walk around in as Yugi | Replaced the episode-menu approach for machine 1: added walkable `yugi_classroom`, `yugi_street`, `yugi_shop` maps to `HarborMap.cs`; new `Assets/Scripts/Series/YugiWorldScreen.cs` with Yugi as the player sprite, Joey/Kaiba/Tea/Grandpa dialogue, story-vs-my deck duels and Esc → Leave machine; generated five original character sprites; added `GameBootstrapper.ShowYugiWorld()`, a main-menu button, machine-1 hook and three `YugiWorldTests`. | Unity 2022.3.55f1 batchmode compile in isolated worktree: 0 errors. Full PlayMode suite: **124 tests, 118 passed, 0 failed, 6 skipped**; all three YugiWorldTests pass. Main project still held by the user's editor. | Human play of the Yugi world; machines 2–8 are still the old episode list (R-27). |
| 33 | 2026-12-21 | Hy4 flash Free (OpenCode) | Write the story design document the user asked for | Added `STORY_DESIGN.md`: restates the user's walkthrough (New Game as Nico, letter/family, shop + 8 machines, machine swap into the protagonist, 8 full RPGs in one RPG, story-vs-my decks, leave machine at any time, Sorn after all 8), the machine table, the "episode = lived scenes, not a menu" rule, honest built/not-built status, and open questions. README points to it. | Document only; no code changed. | User review: confirm the doc matches what they told me. |
| 34 | 2026-12-21 | Hy4 flash Free (OpenCode) | Make RPG Maker tiles/sprites and one event script per episode | Added `RPGMaker/DuelWorld` MZ project (48px tilesets, 4x2 spritesheets for Yugi/Joey/Kaiba/Tea/Grandpa, three map JSON), `BuildRpgMakerProject.py`, `ExportFromRpgMaker.py`, `FetchEpisodeSources.py` (1,213 Wikipedia titles + attribution), `BuildEpisodeScripts.py` (1,215 original talk/walk/duel scripts), Unity `RpgMakerMap.cs` renderer, exported art/maps/scripts, and a script-validation PlayMode test. README/STORY_DESIGN updated. | Unity 2022.3.55f1 batchmode PlayMode: **127 tests, 121 passed, 0 failed, 6 skipped** in an isolated worktree; the new RPG Maker map/sprite/script test passes. | Human play of the MZ tiles and sprites; scripts are data only - machines 2-8 do not execute them yet. |
| 35 | 2026-12-21 | Hy4 flash Free (OpenCode) | Build machine 2 (GX/Jaden) as a script-driven walkable world | Added generic `SeriesWorldScreen.cs`: loads exported RPG Maker maps and per-episode scripts, runs talk/walk/duel scenes, story-vs-my deck duels, leave-machine, save progress. Added GX sprites (Jaden/Alexis/Chazz/Zane/Bastion/Syrus) and three GX maps to the MZ project/export, changed walk scenes to target a named character, added SaveData series fields, `GameBootstrapper.ShowSeriesWorld`, machine-2 hook in the park, and a PlayMode test. | Unity 2022.3.55f1 PlayMode in isolated worktree: **128 tests, 122 passed, 0 failed, 6 skipped**; GX world/script test passes. | Human play of the GX world; machines 3-8 still use the temporary duel entry. |
| 36 | 2026-12-21 | Hy4 flash Free (OpenCode) | Recreate machine-1 episodes 3+ from the Abridged transcripts (LK standard) | Fetched all five Abridged season listings and 89 transcripts from the ygotas wiki into `Docs/EpisodeSources/abridged/` (`FetchAbridgedSources.py`, CC-BY-SA attribution added). New `BuildAbridgedEpisodes.py` parses each transcript into talk/travel scenes, maps locations to existing maps, inserts cataloged duels/memories, and writes scripts by anime-episode anchor; `BuildEpisodeScripts.py` now protects authored episodes via the generated manifest and keeps the index count at the real total. Fixed `EveryEpisodeHasAnRpgScript`, which hardcoded a stale scene index for the authored episode 1. | Unity 2022.3.55f1 PlayMode in an isolated worktree: **139 tests, 133 passed, 0 failed, 6 skipped**. All 86 Abridged-anchored scripts load, no markup remains, no forbidden cast names or pre-debut Rebecca mentions. | Human play of the transcript scripts; 4 Abridged-covered anime episodes (e.g. 5) keep templates because one transcript anchors to the first episode only; episodes 197+ still use templates. |
| 36 | 2026-12-21 | Codex | Machine 1 fan art and tiles | Machine1Cast.png cropped from supplied WebP for four actors, directional Yugi and speaker art. Map tiles.png mapped to classroom, shop and street. Grandpa kept existing art. Checked 16 frames and 900 tile placements offline. Assemblies compiled. Unity PlayMode unverified. |
| 37 | 2026-12-21 | Codex | Nico outside story and machine progression | Eight outside chapters, tower and epilogue, 24 maps, 8 echoes, 64 machine story beats, Machine 1 draft with 115 encounters and 144 interludes. Unity Roslyn compiled both assemblies. Seven isolated Mono tests passed. Offline validation covered all map routes, echo positions and 224 Machine 1 slots. PlayMode unverified. |
| 38 | 2026-12-21 | Codex | Isolate machine narratives and rename Solomon Moto | Removed clue and dialogue overlays, old tower callbacks, pause text and outside portrait leak. Updated generators and saved scene indexing. Both assemblies compiled. Eight isolated tests passed. Scanned 1,215 scripts in each export, 24 maps, matches and interludes. Unity PlayMode unverified. |
| 39 | 2026-12-21 | Codex | Episode one and Hawkins continuity | Rebuilt Episode 1 with two playable duels, card reveal, night call, KaibaCorp and hospital. Rebecca debuts in 41. Egypt gift explained in 42. Both assemblies compiled. Checked 1-42 continuity and five routes offline. No PlayMode run. Tristan uses named dialogue without art. |
| 40 | 2026-12-21 | Codex | Memory Duels and Episode 2 | Added machine pause archive, individual reverse wins, classroom, shop, TV room and Pegasus aftermath plus EPISODE_DESIGN_LOGIC.md. Both assemblies compiled. 11 standalone tests passed. Checked four map routes and catalog keys. Unity PlayMode pending. |
| 41 | 2026-12-21 | Codex | Playable imported scenes and flashbacks | Added staging track, 90 location definitions, 147 flashback scenes and fan-art crops. Both assemblies compiled. Offline C# checked 1396 walking objectives, 2992 reachable targets and all 83 duel events. Unity PlayMode pending. |
| 42 | 2026-12-21 | Codex | LK Standard and script analysis | Added LK_STANDARD.md, 86 selected readings, offline explorer and evidence indexes. Verified all 15566 source entries and 4657 parsed links. Node logic checks passed with mock DOM. No visual browser test. |
| 43 | 2026-12-21 | Codex | Episode 3 ocean liner | Adapted supplied drawing into four location backgrounds with tile collision. Both assemblies compiled. Offline route harness checked 1396 objectives and 83 duel events. No Unity PlayMode session. |
| 44 | 2026-12-21 | Codex | MainDebug playtest controls | Both assemblies compiled. 12 standalone progression tests, route checks, save isolation and single RPG win callback passed. No live Unity UI or native duel test. |
| 34 | 2026-12-21 | Codex | Simplify the RPG title screen | Three choices, overwrite confirmation and PlayerPrefs options. Added menu round-trip test. Game and tests compiled using Unity Roslyn. PlayMode blocked at licensing. |
| 35 | 2026-12-21 | Codex | Replace Crown campaign with invitation and park | Nico opening, park, DP shop, machine checkpoints, temporary next-duel prompts and gated Sorn. Both assemblies compiled. Five SimulationTests passed under Mono with isolated Unity path/log stubs. PlayMode blocked by licensing. |

## 13. Quick reference

### 13.1 Message ids used (from `ocgapi_constants.h`)
`1 RETRY` · `4 START` · `5 WIN` · `33 SHUFFLE_HAND` · `10 SELECT_BATTLECMD` · `11 SELECT_IDLECMD` · `12 SELECT_EFFECTYN` · `13 SELECT_YESNO` · `14 SELECT_OPTION` · `15 SELECT_CARD` · `16 SELECT_CHAIN` · `18 SELECT_PLACE` · `19 SELECT_POSITION` · `20 SELECT_TRIBUTE` · `21 SORT_CHAIN` · `22 SELECT_COUNTER` · `23 SELECT_SUM` · `24 SELECT_DISFIELD` · `25 SORT_CARD` · `26 SELECT_UNSELECT_CARD` · `40 NEW_TURN` · `41 NEW_PHASE` · `50 MOVE` · `53 POS_CHANGE` · `54 SET` · `55 SWAP` · `90 DRAW` · `91 DAMAGE` · `92 RECOVER` · `100 PAY_LPCOST` · `110 ATTACK` · `132 ROCK_PAPER_SCISSORS` · `140 ANNOUNCE_RACE` · `141 ANNOUNCE_ATTRIB` · `142 ANNOUNCE_CARD` · `143 ANNOUNCE_NUMBER`.
Re-verify any id before relying on it; update this list if you correct one.

### 13.2 Reply formats implemented
- Idle: `int32 (index<<16)|kind` — 0 summon, 1 spsummon, 2 reposition, 3 mset, 4 sset, 5 activate, 6 to battle, 7 to end, 8 shuffle.
- Battle: `int32 (index<<16)|kind` — 0 activate, 1 attack, 2 to main 2, 3 to end.
- Yes/no: `int32 0|1`. Option/chain: `int32 index` (chain: `-1` = don't chain).
- Position: `int32` of one position bit (1 FaceUpAtk, 2 FaceDownAtk, 4 FaceUpDef, 8 FaceDownDef).
- Select card / tribute: `int32 0, u32 count, u32 index…`.
- Unselect: `int32 1, int32 index` (indexes selectable first, then already-selected); `int32 -1` = finish/cancel.
- Place: 3 bytes per zone `(player, location bit, sequence)`.
- Announce race: `u64` mask. Attribute: `u32` mask. Number: `int32` index.

### 13.3 Zone-flag bits for place prompts
Own monsters bits 0–6, own spell/trap 8–15, opponent monsters 16–22, opponent spell/trap 24–31; a set bit = **unavailable**. (`Prompt.ZoneBit`.) Verify in M1/M2.

### 13.4 Useful commands
```
git clone --depth 1 https://github.com/edo9300/ygopro-core.git
git clone --depth 1 https://github.com/ProjectIgnis/windbot.git
grep -n "MSG_SELECT_<NAME>" -A40 ygopro-core/playerop.cpp     # prompt layout + reply parsing
grep -n "new_message(MSG_<NAME>)" -A10 ygopro-core/*.cpp      # message writers
```

---

## 14. Definition of done for any checklist item
1. Code compiles with zero errors and no new warnings you can fix.
2. The behavior was **observed** (Play mode, a log, or a test), and the note says how.
3. Edge cases listed in the item's "Done when" are covered or filed in §9.
4. This file is updated (item mark, §3, §9, §12).
5. No copyrighted third-party content was added; new dependencies are in §10.
