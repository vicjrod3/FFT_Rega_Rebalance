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

### 5. Geomancer: Geomancy (formula 36) = MA × (PA + Y) / 2, Y2 (corrected; see the follow-up, item 6)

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

## Follow-up (Regabond's answers, 2026-12-30)

Numbers keep Regabond's 1-8. Raw stats before the job multiplier: PA and MA about 10 at Lv30 and 13 at Lv50. Weapon WP
about 10 at Lv30 and 14 at Lv50. A same-level Squire has about 231 / 298 HP, so the 6-hit target is about 38 / 50.

### 1. "Ignores Faith"

The game's magic damage (formula 8: Fire, Bolt, summons) is MA x Y x Faith(caster) x Faith(target) / 10000.
Draw Out (32), Geomancy (36), the Heaven's line (30) and formula 78 are MA x Y with no Faith step: a 30-Faith caster
and a 90-Faith one hit the same, and a 30-Faith target takes as much as a 90-Faith one. Vanilla is still MA-based.

### 2. Built: the Cyclone fix for Aurablast, Shockwave and Ashura

MonkArts.cs: formula 49 now runs through the punch stat for all of them. XA = power x the punch XA
(PA x (Brave + 130) x 3/400, with Brawler bare-handed), YA = 2, then the core's x0.65 and spread.

| Ability | Power | Lv30 Monk, Brave 70 | Lv50 Monk |
|---|---|---|---|
| Cyclone (adjacent ring) | 0.8 | about 29 each | about 38 |
| Aurablast (range 3, one target) | 0.9 | about 33 | about 43 |
| Shockwave (line) | 0.8 | about 29 each | about 38 |
| Ashura (Samurai, ring; no Brawler with a katana) | 1.2 | about 26 each (PA 11) | about 34 |

### 3. Holy Sword and Dark Sword, as they are now (no change made)

None is in the core. Our hooks change only Crushing Blow (the Dark Knight Brave multiplier).

| Ability (users) | Formula | Y | Damage |
|---|---|---|---|
| Judgment Blade, Northswain's Strike | 45 Holy Sword | 2 | PA x (WP + Y), then a status |
| Cleansing Strike | 45 | 3 | same |
| Hallowed Bolt | 45 | 4 | same |
| Divine Ruination | 45 | 5 | same |
| Crush Armor / Helm / Weapon / Accessory (Meliadoul, Orlandeau) | 46 | 2-5 | PA x WP, then breaks a piece of gear |
| Duskblade | 47 | 0 | PA x WP, the caster recovers that much MP |
| Shadowblade | 48 | 0 | PA x WP, the caster heals that much HP |
| Crushing Blow (Dark Knight) | 103 = alias of 45 | 2 | PA x (WP + 2) x our Brave multiplier (0.8-1.4) |

Users: Agrias (Holy Knight, PA x1.2), Orlandeau (Sword Saint, x1.2), Meliadoul (Divine Knight, x1.3), plus story units.

| | Lv30 (PA 12, WP 10) | Lv50 (PA 15.6, WP 14) | Squire hits to KO, Lv30 / Lv50 |
|---|---|---|---|
| Normal attack in the core (PA x WP x 0.65) | 78 | 142 | 3 / 2.1 |
| Holy Sword Y2 | 144 | 250 | 1.6 / 1.2 |
| Holy Sword Y5 | 180 | 296 | 1.3 / 1.0 |
| Crush, Duskblade, Shadowblade | 120 | 218 | 1.9 / 1.4 |

### 5. Cloud's limits and the breaths, as they are now (no change made)

Formula 78 = MA x Y with the magic chain (element, Shell, Zodiac, weather) and no Faith; not in the core. Holy Breath is
formula 30 = MA x (MA + Y) / 2.

| Ability (user) | Y | Lv30 | Lv50 |
|---|---|---|---|
| Braver (Cloud, MA x1.15) | 8 | 92 | 120 |
| Cross Slash | 12 | 138 | 180 |
| Meteorain | 20 | 230 | 300 |
| Omnislash | 30 | 345 | 450 |
| Cherry Blossom | 42 | 483 | 630 |
| Ice / Fire / Thunder Breath (Reis, MA x1.4) | 12 | 168 | 218 |
| Holy Breath (Reis) | 20, formula 30 | 238 | 348 |
| Ice / Fire / Thunder Breath (monster dragons) | 5 | about 50-65 | about 65-85 |
| Gigaflare (monster) | 7 | about 70-90 | about 90-120 |
| Midgardsormr | 24 | about 240+ | about 310+ |

Cloud's limits need the Materia Blade and charge. Monster numbers depend on the monster's MA, so they're rough.

### 6. Geomancy redesign options (nothing built)

The game's formula 36 is MA x (PA + Y) / 2, Y 2: it already mixes PA and MA, but it multiplies them, so it grows with
level squared and favours units high in both. Geomancer stats (our x0.85 / x0.85): PA 8.5 / 11, MA 8.5 / 11.
Knight PA 11.5 / 15, MA 7.5 / 9.75. Black Mage PA 7 / 9.1, MA 12.5 / 16.25.

| Option | Geomancer Lv30 / Lv50 | Knight secondary | Black Mage secondary |
|---|---|---|---|
| Today (vanilla, outside the core) | 45 / 72 | 39 / 64 | 45 / 73 |
| G1: (PA + MA) / 2 x 6.5 x 0.65, in the core | 36 / 46 | 40 / 52 | 41 / 53 |
| G2: G1, and x1.25 when a Geomancer casts it | 45 / 58 | 40 / 52 | 41 / 53 |
| G3: the game's shape in the core, MA x (PA + 2) / 2 x 0.65 | 29 / 46 | 33 / 54 | 37 / 59 |

- G1 and G2 are flat across levels (like the 6-hit target) and don't care which of PA or MA is high.
- The Geomancer's on-hit cast (its innate) would run at half power in G1 and G2: +18 / +23 on top of its weapon hit.
- G2 gives the Geomancer its edge on its own; G1 leaves the edge to the innate.
- G3 is the smallest change, but still grows faster than HP between Lv30 and Lv50.
