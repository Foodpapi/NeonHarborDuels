"""Generate Assets/Resources/Crown/Episodes.txt - one playable duel per anime episode.

Episode counts and protagonist portrait keys are read from Simulation.cs so the data,
the runtime and CheckCrown.py share a single source of truth. Opponent rosters and
story decks are approximations: each duel is mapped to one of the existing codex
presets rather than a real anime deck list.
"""
from pathlib import Path
import json, re

root = Path('Assets/Resources/Crown')
src = Path('Assets/Scripts/Crown/Simulation.cs').read_text(encoding='utf8')
counts = [int(x.strip()) for x in re.search(r'Counts\s*=\s*\{([^}]*)\}', src).group(1).split(',')]
# actorKeys was removed from Simulation.cs when machine 1 became a playable world;
# keep the original per-machine portrait keys here so the legacy catalog can be regenerated.
heroes = ['puzzle', 'academy', 'mechanic', 'twins', 'performer', 'synthetic', 'host', 'king']
assert len(counts) == len(heroes) == 8

rivals = json.loads((root / 'Rivals.txt').read_text(encoding='utf8'))
presets = [k for k in ('king', 'academy', 'mechanic', 'menkheru', 'performer',
                       'synthetic', 'host', 'gia', 'maria', 'elena', 'marco') if k in rivals]

series = [
    ("Yu-Gi-Oh!", "Yugi Muto", [
        "Seto Kaiba", "Joey Wheeler", "Mai Valentine", "Tea Gardner", "Bandit Keith",
        "Maximillion Pegasus", "Yami Bakura", "Marik Ishtar", "Weevil Underwood",
        "Rex Raptor", "Mako Tsunami", "Serenity Wheeler", "Duke Devlin", "Yami Yugi"]),
    ("Yu-Gi-Oh! GX", "Jaden Yuki", [
        "Alexis Rhodes", "Chazz Princeton", "Zane Truesdale", "Aster Phoenix",
        "Bastion Misawa", "Tyranno Hassleberry", "Blair Flannigan", "Jesse Anderson",
        "Yubel", "Kagemaru", "Sartorius", "Elliot", "Spring", "Jaden Yuki"]),
    ("Yu-Gi-Oh! 5D's", "Yusei Fudo", [
        "Jack Atlas", "Crow Hogan", "Akiza Izinski", "Luna", "Leo", "Greiger",
        "Phantom Rider", "Misty Lown", "Katya", "Bolt", "Tanner", "Barron", "Sly", "Yusei Fudo"]),
    ("Yu-Gi-Oh! ZEXAL", "Yuma Tsukumo", [
        "Astral", "Kaito Tenjo", "Ryoga Kamishiro", "Tori Meadows", "Bronk Stone",
        "Yuma Tsukumo", "Shark", "Fluffal", "Vector", "Nasch", "Dumon", "Alito",
        "Girag", "Rio Kamishiro"]),
    ("Yu-Gi-Oh! ARC-V", "Yuya Sakaki", [
        "Yuto", "Yugo", "Yuri", "Yuzu Hiiragi", "Sora Perse", "Serena", "Rin", "Rumi",
        "Reiji Akaba", "Shay Obsidian", "Noboru Gongenzaka", "Zuzu Boyle",
        "Yusho Sakaki", "Declan Akaba"]),
    ("Yu-Gi-Oh! VRAINS", "Yusaku Fujiki", [
        "Playmaker", "Kogami", "Soulburner", "Lightning", "Ai", "Revolver", "Ghost Gal",
        "Blue Angel", "Brave Max", "Sigma", "Specter", "Faiza", "Ema", "Yusaku Fujiki"]),
    ("Yu-Gi-Oh! SEVENS", "Yuga Ohdo", [
        "Luke Jerald", "Romin Kassidy", "Gakhtlie", "Nail", "Yuga Ohdo", "Sushiyo",
        "Oto", "Mimi", "Roa", "Katta", "Dodo", "Garlic", "Tent", "General"]),
    ("Yu-Gi-Oh! GO RUSH!!", "Yudias Velgear", [
        "Yuhi Ohdo", "Manabu Sai", "Zurui", "Yudias Velgear", "Rova", "Assava",
        "Kuwagata", "Mochiron", "Chiharu", "Hakapasa", "Dorasso", "Bochi", "Yuna", "Gab"]),
]

opening_beats = [
    "The opening hand is already decided.", "A face-down card changes everything.",
    "The field is lit like a stage.", "A voice from the past calls the first move.",
    "The deck shuffles itself.", "Someone else is watching through the visor.",
]
closing_beats = [
    "The last card turns face up.", "The crowd you cannot see applauds.",
    "A memory locks into place.", "The machine saves the replay.",
    "Another name is crossed off the visitor list.",
]

lines = []
for m, (label, hero, roster) in enumerate(series):
    for n in range(counts[m]):
        opponent = roster[n % len(roster)]
        deck = presets[(n // 3) % len(presets)]
        title = "Episode %d — %s" % (n + 1, opponent)
        opening = ("%s / Episode %d. %s sits down across from %s. The machine hands %s a deck "
                   "and a name that is not Nico's. %s" %
                   (label, n + 1, hero, opponent, hero, opening_beats[n % len(opening_beats)]))
        closing = ("%s wins the duel. %s The next episode is already loading." %
                   (hero, closing_beats[n % len(closing_beats)]))
        lines.append('|'.join((heroes[m], deck, title, opening, closing)))

assert len({row.split('|')[2] for row in lines}) == len(lines), 'titles must be unique'
(root / 'Episodes.txt').write_text('\n'.join(lines) + '\n', encoding='utf8')
print('%d episodes across %d machines' % (len(lines), len(series)))
