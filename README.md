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

### Main menu

| Button | Action |
| --- | --- |
| **Enter the Harbor** | Starts a duel against the Harbor Warden. |
| **Sacred Duel (Modern Rules)** | Starts a Sacred Cards duel with Master Rule 5 mechanics against the AI. |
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
    Sacred/                     Master Rule 5 duel mode (engine, AI, codex, screen)
  StreamingAssets/Sacred/
    cards.json                  Sacred Cards card codex (40 cards)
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
