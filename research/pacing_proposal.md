# Pacing proposal: monster HP under 999 at Lv99, and damage by level (draft for Regabond; nothing applied)

2026-12-23. Model: `balance/pacing.py` (also `balance/monster_hp.py`); per-family numbers in `balance/pacing_monsters.csv`.

## Rules taken from Regabond
- Monster HP goes up. **No unit reaches 999 HP before Lv99**; that ceiling is the top of the scale.
- Monks out-hit Knights; Martial Arts keeps its x1.5 on fists.
- Target: about 5-6 normal hits to kill throughout the game; magic may hit harder.
- The monster job stats were tailored for identity, so the proposal keeps each family's rank.

## How the model works
- HP and stats use the game's growth rule: raw = base x 16384, each level adds raw / (growth + level), stat = raw x multiplier.
  Check: a Lv11 Red Panther computes to 78 HP; the game showed 81 (spawn randomness 35-37).
- Jobs: our JobData merged over vanilla. Gear: the best item of each kind whose shop unlock is at or below the level
  (Ch1 start = Lv1 ... Ch4 Bethla = Lv44, Elmdor = Lv48); from Lv70, unsold vanilla gear too. WotL gear (ids 256+, e.g. the
  Akademy Blade) has its own tables and isn't modelled, so Lv10 sword damage reads 20 where Jocea's WP 6 blade did 30.
- Brave 70, Faith 65 both sides; no zodiac, evasion, supports or PA/MA gear bonuses.

## Finding 1: one uniform HP increase can't work
With today's multipliers and growth, the tankiest families already pass 990 before Lv99 at **today's** HP:
Automaton at Lv54, Minotaur Lv69, Sekhret/Dark Behemoth Lv73, Reaver Lv74, Behemoth King Lv78, Greater Malboro Lv84,
Tiamat Lv87, Elder Treant Lv90, Red Dragon Lv93, Greater Hydra Lv95, Behemoth and job 164 at Lv99.
The largest uniform monster spawn base that keeps every family under 990 at Lv99 is **18** (today 35), which would
halve monster HP. So the cap has to come from growth, not from the base.

The cause is growth 3-5 (fast) on the big families: their HP keeps climbing steeply to Lv99.

## Proposal: monster spawn base 35 -> 120, flatter growth per family
- SpawnData row 3 (monsters) HP 35 -> 120 (variance stays 0-2).
- Each family gets a new HP multiplier and growth, fitted to: about 2x today's HP early (Lv10-30), today's ranking kept,
  Lv99 spread 640-975 (worst-case spawn <= 990). The big families keep the top spots; weak ones stay weak.
- Effect: early monsters roughly double, mid-game about 1.8x, late game the big ones flatten under the cap instead of
  running into it. Growth numbers become 20-40 (slow), so HP climbs gently instead of steeply.
- Side effects: the HP scale option (x1.3-x2.0) multiplies SpawnData and would break the cap for monsters: it should
  become humans-only or go. Monsters already in your party keep their old raw HP; only future level-ups follow the new growth.

## Monster HP: today vs proposed (spawn base 35 -> 120)

| Job | Family | Today mult/growth | Today Lv10/30/50/99 | Today reaches 990 | Proposed mult/growth | Proposed Lv10/30/50/99 |
|---|---|---|---|---|---|---|
| 145 | Automaton | 190/3 | 216/548/881/1695 | Lv54 | 239/40 | 349/489/629/972 |
| 128 | Minotaur | 185/4 | 181/440/699/1333 | Lv69 | 234/39 | 343/484/624/968 |
| 129 | Sekhret | 175/4 | 171/416/661/1261 | Lv73 | 229/39 | 336/474/611/948 |
| 135 | Dark Behemoth | 175/4 | 171/416/661/1261 | Lv73 | 229/39 | 336/474/611/948 |
| 150 | Reaver | 140/3 | 159/404/649/1249 | Lv74 | 212/35 | 317/459/600/946 |
| 134 | Behemoth King | 165/4 | 161/392/623/1189 | Lv78 | 216/37 | 320/457/593/927 |
| 132 | Greater Malboro | 181/5 | 158/369/580/1098 | Lv84 | 217/39 | 318/449/579/898 |
| 141 | Tiamat | 120/3 | 136/346/556/1071 | Lv87 | 193/33 | 292/429/565/899 |
| 126 | Elder Treant | 170/5 | 148/347/545/1031 | Lv90 | 208/37 | 308/440/571/893 |
| 138 | Red Dragon | 165/5 | 144/336/529/1000 | Lv93 | 201/36 | 299/430/560/880 |
| 140 | Greater Hydra | 110/3 | 125/317/510/981 | Lv95 | 178/30 | 275/413/551/888 |
| 164 | job 164 | 180/6 | 144/324/504/945 | Lv99 | 200/37 | 296/423/549/858 |
| 133 | Behemoth | 155/5 | 135/316/497/940 | Lv99 | 194/35 | 290/420/549/866 |
| 127 | Wisenkin | 150/5 | 131/306/481/909 | - | 185/33 | 280/411/541/861 |
| 136 | Dragon | 145/5 | 126/296/465/879 | - | 178/32 | 271/401/530/847 |
| 137 | Blue Dragon | 145/5 | 126/296/465/879 | - | 178/32 | 271/401/530/847 |
| 168 | job 168 | 160/6 | 128/288/448/840 | - | 188/35 | 281/407/532/839 |
| 130 | Malboro | 175/7 | 130/283/436/811 | - | 187/36 | 278/400/521/818 |
| 139 | Hydra | 90/3 | 102/259/417/803 | - | 150/26 | 239/373/506/833 |
| 144 | Byblos | 130/5 | 113/265/417/788 | - | 167/31 | 256/382/507/814 |
| 131 | Ochu | 145/6 | 116/261/406/761 | - | 170/32 | 259/383/506/809 |
| 153 | Archaeodaemon | 145/6 | 116/261/406/761 | - | 170/32 | 259/383/506/809 |
| 124 | Dryad | 160/7 | 119/259/399/742 | - | 176/34 | 265/386/506/802 |
| 105 | Vampire Cat | 120/5 | 104/244/384/727 | - | 156/29 | 243/368/492/798 |
| 154 | Ultima Demon | 155/7 | 115/250/386/718 | - | 171/34 | 257/375/492/779 |
| 125 | Treant | 135/6 | 108/243/378/708 | - | 161/31 | 247/368/489/784 |
| 102 | Exploder | 130/6 | 104/234/364/682 | - | 153/29 | 238/361/483/783 |
| 99 | Gobbledyguck | 110/5 | 96/224/352/667 | - | 143/27 | 226/349/471/772 |
| 167 | job 167 | 190/10 | 120/241/362/658 | - | 180/38 | 265/376/487/758 |
| 111 | Skeletal Fiend | 105/5 | 91/214/336/636 | - | 134/25 | 216/340/463/766 |
| 120 | Cockatrice | 105/5 | 91/214/336/636 | - | 134/25 | 216/340/463/766 |
| 104 | Coeurl | 120/6 | 96/216/336/630 | - | 143/28 | 224/343/461/751 |
| 107 | Squidraken | 120/6 | 96/216/336/630 | - | 143/28 | 224/343/461/751 |
| 169 | Red Panther | 120/6 | 96/216/336/630 | - | 143/28 | 224/343/461/751 |
| 170 | Goblin | 120/6 | 96/216/336/630 | - | 143/28 | 224/343/461/751 |
| 108 | Mindflayer | 100/5 | 87/204/320/606 | - | 133/26 | 212/331/449/738 |
| 114 | Revenant | 100/5 | 87/204/320/606 | - | 133/26 | 212/331/449/738 |
| 165 | job 165 | 180/11 | 110/215/320/577 | - | 166/36 | 247/355/463/726 |
| 97 | Goblin | 120/7 | 89/194/299/556 | - | 136/28 | 213/326/438/714 |
| 109 | Skeleton | 120/7 | 89/194/299/556 | - | 136/28 | 213/326/438/714 |
| 173 | Chocobo | 120/7 | 89/194/299/556 | - | 136/28 | 213/326/438/714 |
| 117 | Plague Horror | 90/5 | 78/183/288/545 | - | 114/22 | 190/309/428/719 |
| 96 | Red Chocobo | 100/6 | 80/180/280/525 | - | 120/24 | 195/311/426/708 |
| 98 | Black Goblin | 100/6 | 80/180/280/525 | - | 120/24 | 195/311/426/708 |
| 123 | Wild Boar | 100/6 | 80/180/280/525 | - | 120/24 | 195/311/426/708 |
| 171 | Black Goblin | 100/6 | 80/180/280/525 | - | 120/24 | 195/311/426/708 |
| 166 | job 166 | 150/10 | 95/190/286/520 | - | 146/32 | 222/329/435/695 |
| 106 | Piscodaemon | 110/7 | 81/178/274/510 | - | 125/26 | 199/311/422/694 |
| 151 | Keeper of Darkness | 110/7 | 81/178/274/510 | - | 125/26 | 199/311/422/694 |
| 110 | Bonesnatch | 95/6 | 76/171/266/498 | - | 110/22 | 183/298/413/694 |
| 113 | Ghast | 95/6 | 76/171/266/498 | - | 110/22 | 183/298/413/694 |
| 119 | Steelhawk | 95/6 | 76/171/266/498 | - | 110/22 | 183/298/413/694 |
| 122 | Swine | 105/7 | 78/169/261/486 | - | 115/24 | 187/298/408/678 |
| 162 | job 162 | 140/10 | 89/178/267/485 | - | 137/31 | 210/313/416/667 |
| 163 | job 163 | 150/11 | 91/179/266/481 | - | 142/32 | 216/320/423/676 |
| 116 | Ahriman | 90/6 | 72/162/252/472 | - | 104/21 | 175/289/402/680 |
| 101 | Grenade | 100/7 | 74/161/249/463 | - | 107/22 | 178/290/401/675 |
| 103 | Red Panther | 100/7 | 74/161/249/463 | - | 107/22 | 178/290/401/675 |
| 115 | Floating Eye | 100/7 | 74/161/249/463 | - | 107/22 | 178/290/401/675 |
| 172 | Bomb | 100/7 | 74/161/249/463 | - | 107/22 | 178/290/401/675 |
| 94 | Chocobo | 110/8 | 76/162/248/457 | - | 112/24 | 182/290/397/661 |
| 95 | Black Chocobo | 95/7 | 70/153/236/440 | - | 103/22 | 171/279/386/650 |
| 112 | Ghoul | 95/7 | 70/153/236/440 | - | 103/22 | 171/279/386/650 |
| 118 | Jura Aevis | 95/7 | 70/153/236/440 | - | 103/22 | 171/279/386/650 |
| 121 | Pig | 90/7 | 66/145/224/417 | - | 95/20 | 162/271/379/645 |
| 100 | Bomb | 100/8 | 69/147/225/416 | - | 101/22 | 168/274/379/637 |
| 160 | job 160 | 110/12 | 65/124/183/328 | - | 93/23 | 153/246/339/567 |
| 161 | job 161 | 80/13 | 46/86/126/224 | - | 47/13 | 92/173/253/451 |


### Families that look out of line (check, may be intended)
The middle tier is weaker than the first tier at every level (Lv10/30/99):
- Chocobo 76/162/457 > **Black Chocobo** 70/153/440 (< Red Chocobo 80/180/525)
- Goblin 89/194/556 > **Black Goblin** 80/180/525 (< Gobbledyguck 96/224/667)
- Skeleton 89/194/556 > **Bonesnatch** 76/171/498 (< Skeletal Fiend 91/214/636)
- Floating Eye 74/161/463 vs **Ahriman** 72/162/472 (about equal)
- Dryad 119/259/742 > **Treant** 108/243/708 (< Elder Treant 148/347/1031)
- Malboro 130/283/811 > **Ochu** 116/261/761 (< Greater Malboro 158/369/1098)
- Squidraken 96/216/630 > **Mindflayer** 87/204/606 (the third tier is below the second)
- Minotaur 181/440/1333 > **Sekhret** 171/416/1261 (third below second)
- Growth 3 (very fast) on Hydra, Greater Hydra, Tiamat, Reaver, Automaton: they gain HP much faster than other families.
- Two Red Panther rows (103: 100/7, 169: 120/6) and two Goblin rows (97, 170): 169/170 are probably special variants.
The fit keeps these as they are; if any is a mistake, fix the rank first and the fit follows.

## Player damage per action by level

| Action | Lv10 | Lv20 | Lv30 | Lv50 | Lv70 | Lv99 |
|---|---|---|---|---|---|---|
| Knight, sword | 20 (Longsword) | 48 (Coral Sword) | 56 (Coral Sword) | 108 (Icebrand) | 120 (Icebrand) | 156 (Icebrand) |
| Knight, sword + Doublehand | 40 (Longsword) | 96 (Coral Sword) | 112 (Coral Sword) | 216 (Icebrand) | 240 (Icebrand) | 312 (Icebrand) |
| Thief, knife | 20 (Mage Masher) | 30 (Platinum Dagger) | 35 (Platinum Dagger) | 48 (Orichalcum Dirk) | 70 (Zwill Straightblade) | 84 (Zwill Straightblade) |
| Archer, bow | 20 (Silver Bow) | 30 (Ice Bow) | 36 (Mythril Bow) | 64 (Artemis Bow) | 110 (Perseus Bow) | 121 (Perseus Bow) |
| Samurai, katana | 0 (-) | 0 (-) | 44 (Murasame) | 75 (Kiku-ichimonji) | 154 (Chirijiraden) | 176 (Chirijiraden) |
| Monk, fists + Martial Arts | 32 (bare hands) | 36 (bare hands) | 42 (bare hands) | 54 (bare hands) | 66 (bare hands) | 80 (bare hands) |
| Dragoon, Jump (spear) | 0 (-) | 54 (Javelin) | 73 (Mythril Spear) | 108 (Partisan) | 264 (Javelin) | 336 (Javelin) |
| Ninja, Throw shuriken | 0 (-) | 32 (Shuriken) | 54 (Fuma Shuriken) | 80 (Yagyu Darkrood) | 96 (Yagyu Darkrood) | 112 (Yagyu Darkrood) |
| Black Mage, Fira | 67 (Q 23) | 77 (Q 23) | 87 (Q 23) | 116 (Q 23) | 135 (Q 23) | 174 (Q 23) |
| Black Mage, Firaga | 91 (Q 31) | 104 (Q 31) | 117 (Q 31) | 156 (Q 31) | 183 (Q 31) | 235 (Q 31) |

Stats used: Lv10 Knight PA 5, Monk PA 6, Thief Sp 7, BM MA 7; Lv20 Knight PA 6, Monk PA 7, Thief Sp 8, BM MA 8; Lv30 Knight PA 7, Monk PA 8, Thief Sp 9, BM MA 9; Lv50 Knight PA 9, Monk PA 10, Thief Sp 10, BM MA 12; Lv70 Knight PA 10, Monk PA 12, Thief Sp 12, BM MA 14; Lv99 Knight PA 13, Monk PA 15, Thief Sp 14, BM MA 18

## Hits to kill (sword Knight / Monk fists / Firaga) - target about 5-6

| Target | Lv10 | Lv20 | Lv30 | Lv50 | Lv70 | Lv99 |
|---|---|---|---|---|---|---|
| Goblin today | 5/3/1 | 3/4/2 | 4/5/2 | 3/6/2 | 4/7/3 | 4/7/3 |
| Goblin proposed | 11/7/3 | 6/8/3 | 6/8/3 | 5/9/3 | 5/9/4 | 5/9/4 |
| Bomb today | 4/3/1 | 3/3/2 | 3/4/2 | 3/5/2 | 3/5/2 | 3/6/2 |
| Bomb proposed | 9/6/2 | 5/7/3 | 5/7/3 | 4/8/3 | 5/8/3 | 5/8/3 |
| Red Panther today | 4/3/1 | 3/4/2 | 3/4/2 | 3/5/2 | 3/6/2 | 3/6/2 |
| Red Panther proposed | 9/6/2 | 5/7/3 | 6/7/3 | 4/8/3 | 5/8/3 | 5/9/3 |
| Minotaur today | 10/6/2 | 7/9/3 | 8/11/4 | 7/13/5 | 8/15/6 | 9/17/6 |
| Minotaur proposed | 18/11/4 | 9/12/4 | 9/12/5 | 6/12/4 | 7/12/5 | 7/13/5 |
| Behemoth today | 7/5/2 | 5/7/3 | 6/8/3 | 5/10/4 | 6/11/4 | 7/12/4 |
| Behemoth proposed | 15/10/4 | 8/10/4 | 8/10/4 | 6/11/4 | 6/11/4 | 6/11/4 |
| Dragon today | 7/4/2 | 5/6/3 | 6/8/3 | 5/9/3 | 6/10/4 | 6/11/4 |
| Dragon proposed | 14/9/3 | 7/10/4 | 8/10/4 | 5/10/4 | 6/10/4 | 6/11/4 |
| Automaton today | 11/7/3 | 8/11/4 | 10/14/5 | 9/17/6 | 11/19/7 | 11/22/8 |
| Automaton proposed | 18/11/4 | 9/12/5 | 9/12/5 | 6/12/5 | 7/12/5 | 7/13/5 |
| Knight (armor+helm) | 7/5/2 (137 HP) | 5/6/3 (213 HP) | 6/7/3 (288 HP) | 5/9/3 (447 HP) | 5/9/3 (542 HP) | 4/8/3 (622 HP) |
| Thief (clothing+hat) | 5/3/2 (95 HP) | 4/5/2 (145 HP) | 4/5/2 (207 HP) | 3/6/2 (295 HP) | 3/6/2 (349 HP) | 3/6/2 (414 HP) |
| Black Mage (robe+hat) | 4/3/1 (68 HP) | 3/3/1 (98 HP) | 3/4/2 (143 HP) | 3/5/2 (225 HP) | 3/5/2 (272 HP) | 3/5/2 (330 HP) |


(First number = sword Knight, second = Monk fists, third = Firaga. Human rows: on-level armor and helm, or clothing/robe and hat.)

## Finding 2: where damage drifts
1. **Swords jump at Ch4.** Icebrand (WP 12, Ch4 start) nearly doubles Knight damage from Lv30 (56) to Lv50 (108).
   Ch3 swords are WP 7-9, so the step is large. Lever: Icebrand WP 12 -> 10, Runeblade 9 -> 10 (smoother curve).
   Also moves human-vs-human balance (Knights hit humans harder from Ch4).
2. **Monk fists fall behind late.** Fists grow only with PA: 32 at Lv10 but 80 at Lv99, while the Knight goes 20 -> 156.
   Monks out-hit Knights early (as you want) but drop to half by Lv50. Lever (smallest): let Martial Arts grow with level,
   x1.5 at Lv1 rising to about x2.5 at Lv99 (x(1.5 + level/100)). Barely changes the Lv8 hit you tested (38 -> 40) and puts a Lv99
   Monk at about 134 (a Knight with Icebrand does 156, about 130 with Icebrand at WP 10). Also affects Monks vs humans.
3. **Doublehand doubles everything:** 312 at Lv99 is 2-3 hits on anything. Lever: Doublehand x1.5 instead of x2.
4. **Unsold ultimate weapons** (Javelin WP 16 for Jump, Chirijiraden WP 22, Excalibur/Ragnarok/Chaos Blade) roughly halve
   hits-to-kill once found. That may be the reward you want; if not, trim their WP.
5. **Magic** stays flat at 2-4 hits (Firaga 91 at Lv10 to 235 at Lv99), which fits "magic may hit harder". No change.
6. **Human enemies** take 4-6 Knight hits (heavy armor), 3-5 (clothing), 3 (robes) at every level: steady, so no HP change
   is needed for humans beyond the Ch4 sword step.

## Humans and the cap
- At HP scale x1.0, only **Reis's Dragonkin and Holy Dragon jobs (growth 5)** pass 999 before Lv99 with Maximillian +
  Grand Helm (1048 / 1100). Lever: their growth 5 -> 8.
- At HP scale x2.0 every special knight/unique job passes 999 (1090-1880). Another reason to cap or drop that option.

## Hard (Tactician)
Our difficulty table scales damage (90/110/80/100), not HP, so Hard never pushes HP toward the cap. If Hard should be
tougher, change its damage percentages, not HP.

## Decisions for Regabond
1. Monster spawn base 35 -> 120 with the fitted per-family multiplier/growth (table above)? Or a smaller base (100) for
   less early bulk?
2. Fix any of the flagged families first?
3. Damage levers: Icebrand/Runeblade WP, Martial Arts growing with level, Doublehand x1.5, ultimate weapons: which ones?
4. HP scale option: humans-only, or remove?
5. Reis's growth 5 -> 8?
