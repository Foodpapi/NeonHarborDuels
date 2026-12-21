# Duel World — Story Design Document

> This is my understanding of what you told me, written back to you so you can check it.
> If anything here is wrong, it is my understanding, not your instruction — tell me and I'll fix the document
> and the game to match.

---

## 1. The one-sentence version

You play as **Nico**, who is invited to **Duel World**, a virtual-reality theme park where you can
play duels from the past. The park has **8 machines**. Entering a machine does not show you a menu —
it **puts you inside that anime's protagonist**, and you live their life as a **fully playable RPG**.
Clear all 8 games and you unlock the final fight with **Sorn**.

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
11. **After all 8 machines are beaten**, the final fight with **Sorn** happens.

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

### 4.4 The end
The final confrontation with **Sorn** is locked until **all 8 machines are complete**. It is the
reward for finishing every series' RPG, not something available from the start.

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

## 7. What is built right now, and what is not

### Built (machine 1 vertical slice)
- **Duel World · Machine 1: Play as Yugi** on the main menu, and the season-1 machine on the
  machines screen.
- You are **Yugi Muto** — his sprite is the player. WASD/arrows move, E talks.
- Three walkable maps: **classroom → after-school street → Grandpa's card shop**.
- **Joey** challenges you in class; **Kaiba** overhears about the shop once Joey is beaten;
  **Tea** is in class; **Grandpa** is at the shop.
- Each duel offers **Yugi's story deck** or **your own deck**.
- **Esc → Leave machine** returns to Nico, and your `yugi.*` progress persists.
- Generated character art for Yugi, Joey, Kaiba, Tea and Grandpa.

### Not built yet
- The **letter / family / Nico's excitement** opening sequence.
- A proper **Duel World hub** that is only a shop and 8 machines (the current hub is still the old
  "Crown of Memory" 9-room story).
- **Machines 2–8 as full RPGs** — they still open the older episode list.
- The real anime dialogue, exact decks and art; current content is my approximation.
- The **Sorn final fight** wired to the new "all 8 RPGs complete" condition.

## 8. What I still need from you

1. **The letter scene** — who is in Nico's family, what they say, what Nico says back.
2. **The hub** — how it looks, where the shop and machines sit, whether Nico walks around in it.
3. **Machine 2 onward** — for each series, which places and characters matter first, and how one
   episode ends and the next begins.
4. **"Beating a machine"** — is it finishing the last episode of that anime's story?
5. **Sorn** — how the final fight is reached and what happens when you win.

---

**Bottom line:** you want a theme park you walk around as Nico, eight machines that each drop you
into a different person's life as a real RPG, story-driven duels with two deck choices, and Sorn at
the end. I now understand "8 full RPGs in one RPG" as the defining requirement, and machine 1 is the
first proof of it.
