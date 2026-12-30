# Ability audit: what still runs outside the damage core (2026-12-30)

Regabond asked for a list of abilities that may need the same kind of fix Pummel and Cyclone got. This is read only:
no ability was changed.

## How this list was made

- **The data:** every action ability (ids 1–367) listed in any job's skillset, read from the game's exe tables, with
  our action overrides (overrideabilityactiondata.nxd) applied on top.
- **The formula names:** skeewirt's fft-tic-reference (CC BY 4.0), which decodes the current build.
- **In the core, and left out of this list:** formulas 1, 2, 3, 5, 6, 7 (weapon), 8 (damage magic), 12 (healing
  magic) and Throw (99). Cyclone and Pummel are in the core as of 2.40.x.
- **The yardstick:** a normal attack is built to take about 6 hits to KO a same-level Squire, about 38 a hit at Lv30
  and 50 at Lv50 (Squire HP about 231 and 298). A punch from a Lv30 Monk is about 36.
- **The stats used**, with the new growth (step 1 tables):

  | Job | Lv30 | Lv50 |
  |---|---|---|
  | Squire PA | 10 | 13 |
  | Monk PA | 13 | 17 |
  | Samurai PA / MA | 11 / about 9 | 14 / about 12 |
  | Geomancer MA | 8 | 11 |

  Samurai MA uses the game's own multiplier, since we don't change it.
- **Faith:** formulas that ignore Faith are marked.

## Verdicts, most off-target first

### 1. Samurai: Draw Out (Iaido), formula 32 = MA × Y, no Faith, not in the core

All of these are area spells and cost no MP; only the katana can break.

| Ability | Y | Lv30 | Lv50 | Hits to KO a Squire (Lv30) |
|---|---|---|---|---|
| Kotetsu | 12 | 108 | 144 | 2.1 |
| Kiku-ichimonji | 16 | 144 | 192 | 1.6 |
| Muramasa | 18 | 162 | 216 | 1.4 |
| Chirijiraden | 30 | 270 | 360 | 1 |

- Bizen Osafune (formula 33, MP damage, Y4) and Murasame (formula 35, heal, MA × 12, about 108) are in the same
  family.
- **Verdict: much too strong.** That's about 3–7 punches to every target in the area, with no Faith and no ×0.65.
- **Fix idea:** put it in the core as magic: MA × Y × 0.65 × spread, with Y retuned per tier like the spells (9, 14,
  18). Or keep Y and add Faith.

### 2. Monk: Aurablast, Shockwave, and the Samurai's Ashura, formula 49 = A × (PA + Y) / 2

This is the same formula Cyclone had. A is PA × Brawler.

| Ability | Lv30 | Lv50 | Lv30 vs a punch |
|---|---|---|---|
| Aurablast (Y2, range 3) | about 133 | about 225 | about 3.7× |
| Shockwave (Y0, line through 8 tiles) | about 114 | about 200 | |
| Ashura (Samurai, no Brawler, area) | about 66 | about 112 | |

- **Verdict: too strong, and it grows with PA squared.** It's weak for the old low-PA units and strong for new ones.
- **Fix idea:** do what Cyclone got. Use the punch stat × a power: Aurablast about 0.8 of a punch at range,
  Shockwave about 0.7 along the line. Ashura goes in with Draw Out (point 1).

### 3. Holy Sword and Dark Sword (Agrias, Orlandeau, Meliadoul and others; uniques only)

- **Holy Sword** (formula 45) = PA × (WP + Y), Y 2–5. That's about 1.8–2.3× a normal attack, often hits an area, and
  carries a status.
- **Crush, Duskblade and Shadowblade** (formulas 46–48) = PA × WP. About 1.5× a normal attack, plus breaking a piece
  of gear or draining.
- **Community:** these are the famous game-breakers, Orlandeau above all. TV Tropes and the tier lists agree; those
  pages were blocked when I fetched them, but the search snippets say so.
- **Verdict: too strong** (by design in the original game).
- **Fix idea:** put them in the core (×0.65 and the spread), so Holy Sword is about 1.2–1.5× an attack.

### 4. Dark Knight: Infernal Strike (102), Crushing Blow (103), Abyssal Blade (104), Unholy Sacrifice (105), Sanguine Sword (60)

- **Infernal Strike:** PA × WP × 0.8, not in the core. About 1.23× an attack, and it drains MP.
- **Crushing Blow:** works like Holy Sword (formula 45, Y2). About 1.8×.
- **Abyssal Blade:** WP + 3 next to the target. Stronger than an attack at close range.
- **Unholy Sacrifice:** based on the caster's max HP and MA.
- **Sanguine Sword:** uses formula 60, the same number as Chant.
- On top of all of this sits our new Brave multiplier, ×0.8 to ×1.4.
- **Verdict: probably too strong.** Unholy Sacrifice is unknown without a test.
- **Fix idea:** put them in the core as weapon attacks × a power. Read Sanguine Sword's formula 60 path before the
  next test.

### 5. Geomancer: Geomancy (formula 36) = MA × (MA + Y) / 2, Y2

- Lv30 about 40, Lv50 about 66: about 1.05× and 1.3× the yardstick. It always hits and can add a status.
- The Geomancer innate also casts it on every weapon hit.
- **Verdict:** fine at Lv30 and grows past target later, because MA is squared. With the innate it doubles a weapon
  hit.
- **Fix idea:** MA × Y × 0.65 in the core, so it stays flat at about 1× across levels.

### 6. Squire: Rush and Throw Stone (formula 55) = PA × a random 1..Y

| Ability | Lv30 | Lv50 |
|---|---|---|
| Rush (Y4) | 10–40, average 25 | 13–52, average 32 |
| Throw Stone (Y2) | 10–20 | 13–26 |

- **Verdict:** weak and swingy. That's fine for an opener skill, but it doesn't use Brave or WP.
- **Fix idea:** the punch-style core with a fixed power (Rush 0.8 of an attack plus knockback, Throw Stone 0.4 at
  range).

### 7. Monk: Chakra (formula 52) = PA × 5 healing, with Brawler

- About 97 HP at Lv30 and 125 at Lv50 to the Monk and its neighbours, plus half that in MP. Costs no MP.
- **Verdict:** strong, but it's a heal.
- **Fix idea:** leave it, or use about PA × 4.

### 8. Fine as they are (percentage or status formulas, which scale with the target)

- Gravity, Graviga and Lich (formula 9, % of max HP).
- Raise and Arise; Death; Invigoration and Empowerment (% of max HP or MP).
- All status spells; Steal; Speechcraft; the Rend abilities.
- Dances and songs: our PerformerHooks set those.

### Uniques and monsters (formulas 30, 31, 66, 67, 71, 78, 83)

- **Heaven's Wrath and Nether line** (formulas 30 and 31): MA × averaged Y, with Nether's inverse Faith.
- **Construct moves** (formula 66): PA × Y.
- **Missing-HP damage** (formula 67): Revengeance, Blade Burst, Almagest.
- **Cloud's limits and dragon breaths** (formula 78): MA × Y with no ×0.65. Omnislash Y30 and Cherry Blossom Y42 are
  like Chirijiraden.
- **Verdict:** formula 78 (Cloud, Reis, the breaths) is too strong for the same reason as Draw Out. Same fix: MA × Y
  in the core.

## What others say

### Where I looked

- **Blocked (HTTP 403, so not read):** Aerostar's Battle Mechanics Guide (video-games-museum.com), TV Tropes and the
  ffhacktics wiki.
- **Read:**
  - wccftech's Ivalice Chronicles job tier list:
    https://wccftech.com/how-to/final-fantasy-tactics-the-ivalice-chronicles-job-tier-list-best-jobs-to-use/
  - Search snippets: hacktheminotaur, dtgre, Kotaku, and rpgsite and mp1st patch notes.

### Where they agree with our data

- **Samurai** ranks high; Iaido is called "magic-based" with no MP cost. It ignores Faith, as our code read shows.
- **Arithmetician** is called "one of the most broken" jobs, and its damage was nerfed in Ivalice Chronicles. Its
  Arithmeticks are kinds the game runs in code; they're not in this list.
- **Geomancy** "always hits" and "ignores Faith." Our formula 36 read agrees: no Faith, the magic chain without a
  Faith step.
- **Holy Sword and Orlandeau** are the classic game-breakers. That fits PA × (WP + Y) outside the core.
- **Rush** is "a physical attack with a high chance of knock-back." The ffhacktics snippet gives "XA × 1..Y". That
  matches formula 55.

### Where they don't

- The tier list rates the Monk's Aurablast and Shockwave only as good utility. With the new growth our numbers make
  them strong. The community is describing the vanilla stats, where PA is lower.

### Ivalice Chronicles patch notes

- Patch 1.3.0 adjusted battle balance in Squire mode only.
- Nothing about the abilities above.

## Suggested order, if Regabond wants fixes

1. Draw Out and formula 78 (Cloud, breaths) into the core as magic.
2. Aurablast, Shockwave and Ashura: the Cyclone treatment.
3. Holy Sword, Dark Sword and the Dark Knight's 102–104 into the core as weapon attacks × a power.
4. Geomancy: MA × Y in the core.
5. Rush and Throw Stone: optional.

Each is a hook or a data change of the same kind as MonkArts.cs. Every number above should be checked in the test
log before tuning.
