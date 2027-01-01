"""In-game Guide (Tutorial > Lessons) pages for Regabond's changes (final docs pass, 2027-01-01).
Starts from the game's own guide.en.nxd / guidepage.en.nxd (Mod Studio's unpacked copy, read-only) and writes the edited
tables to the mod's nxd folder and to Options/Text/Regabond (the Text option copies them; Vanilla removes them).
Usage: python -I -X utf8 tools/guide_text.py <FF16Tools.CLI.exe> <unpacked game nxd dir> <work dir>"""
import os, shutil, sqlite3, subprocess, sys
TOOL, SRC, WORK = sys.argv[1:4]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')
NXD = os.path.join('FFTIVC', 'data', 'enhanced', 'nxd')
OUTS = [os.path.join(MOD, NXD), os.path.join(MOD, 'Options', 'Text', 'Regabond', NXD)]

# (guide key, page) -> (title, text). A page that the game doesn't have is added.
PAGES = {
    (3052, 2): ('Missions', "One random battle in three comes with a mission, named in the objective line as the battle "
        "begins:\n- Defeat the leader! At half HP, the leader calls two more foes.\n- Protect the VIP! An ally who must "
        "not fall.\n- Survive 6 turns! Two more foes arrive on your third turn.\n- Defeat half of the enemies!\n"
        "- Open all 3 treasure chests! Three fallen soldiers behind the enemy lines turn into chests before anyone "
        "moves, on top of the usual foes. Step on one to take the gear it held, a little below your party's level. A foe "
        "that reaches a chest first takes it, and a soldier raised before it turns falls again.\n- Hold the outlined tile for 4 turns! Keep one of your units on the "
        "yellow-green outlined tile through 4 of your turns in a row; the battle menu shows the count.\n\nDefeating "
        "every enemy wins as ever. A battle continued from a mid-battle save keeps no mission."),
    (3052, 3): ('Bonus Goals', "One random battle in three also sets a bonus goal, shown under the objective:\n"
        "- Nobody falls: win with no ally KO'd for 25% more gil.\n- Win fast: win within the number of your turns shown "
        "(the enemy count + 2, at least 4), and each unit earns 100 General JP.\n- Leader first: defeat the leader before any other foe to win a piece of its gear.\n"
        "- Open the chest behind their lines: one more fallen soldier lies past the enemies and turns into a chest; "
        "its gear is close to your party's level.\n- Spare a foe: win the mission with a human foe asleep, stopped, charmed or petrified, and it asks to join you.\n\n"
        "The objective line also names the season and the weather of the battle."),
    (3259, 0): ('Winter and Summer', "The seasons of Ivalice turn with every month: a month of winter, then a month of "
        "summer, and so on through the year. The objective line at the start of a random battle names the season.\n\n"
        "In winter, the rain that would fall on a battlefield comes down as snow, and the green battlegrounds lie "
        "white. In summer, the snow turns back to rain.\n\nIn winter, an outdoor story battle has a 1 in 4 chance of "
        "snow."),
    (3260, 0): ('Weather and Time of Day', "The weather changes from battle to battle and depends on the area. The "
        "objective line names it.\n- Rain: no effect in battle.\n- Storm: lightning attacks +25%, fire attacks -25%; "
        "marshes slow movement.\n- Snow: ice attacks +25%, fire attacks -25%.\n- Fog: bows, guns and throws from 3 or "
        "more tiles away miss 20% more often.\n- Firestorm (Mount Bervenia; rarely the Zeklaus and Beddha deserts): "
        "fire attacks +25%, ice attacks -25%."),
    (3260, 1): ('Weather and Time of Day', "An area never has the same weather three battles in a row. Enemies are "
        "affected the same way, and take it into account.\n\nSome story battles have their own weather: storms at "
        "Riovanes Castle Roof and Fort Besselat, fog at Golgollada Gallows and Lake Poescas, rain at Finnath Creek.\n\n"
        "At night, the reduced visibility will lower the accuracy of bows and crossbows."),
    (3010, 2): ('Changes in Bravery', "Two items move bravery for one battle: a Lion's Heart raises it by 6, a Hare's "
        "Foot lowers it by 6. Each works once per unit per battle, the two cancel each other, and the change ends with "
        "the battle."),
    (3012, 1): ('Changes in Faith', "Two items move faith for one battle: a Saint's Candle raises it by 6, an Ash of "
        "Doubt lowers it by 6. Each works once per unit per battle, the two cancel each other, and the change ends with "
        "the battle."),
    (3010, 3): ('Changes in Bravery', "In battle, bravery shifts by 3 with how a unit fights, each at most once per "
        "turn:\n- Valor (+3): hitting a foe from the front or side, surviving a critical hit, landing a KO.\n- Shaken "
        "(-3): hit from behind, an ally knocked out nearby, ending a turn with no foe within 5 tiles.\n\nEach KO a unit "
        "lands locks 3 of it for the battle (up to 4). At the end of each turn the rest drifts 2 back. It goes at most 12 "
        "from the unit's own bravery, never below 10, and nothing is kept after the battle. Helmets add 3 while worn; "
        "Bracers add 1 each turn (up to 6)."),
    (3012, 2): ('Changes in Faith', "In battle, faith shifts by 3 with how a unit fights, each at most once per turn:"
        "\n- Devotion (+3): casting a spell, being healed or buffed by a spell, ending a turn next to an ally.\n- Doubt "
        "(-3): a spell that misses, is nullified or absorbed, losing buffs, ending a turn alone near a foe.\n\nAt the end "
        "of each turn it drifts 2 back. It goes at most 12 from the unit's own faith, and nothing is kept after the battle. "
        "Hats and robes add 3 while worn; a Japa Mala adds 1 each turn and a Cursed Ring takes 1 (up to 6)."),
    (3013, 2): ('Influence of the Zodiac', "During a unit's turn, the tile of every other unit is coloured by its zodiac "
        "compatibility with the unit whose turn it is:\n- Green: best (150%).\n- Blue: good (125%).\n- White: neutral.\n- "
        "Red: bad (75%).\n\nGreen and blue step aside while a target range is shown on that tile."),
    (3105, 2): ('An Introduction to Jobs', "Five prestige jobs open for generic units when two job levels are met, and "
        "show on the job screen's second page:\n- Holy Knight: knight Lv. 6 and white mage Lv. 6.\n- Divine Knight: monk "
        "Lv. 6 and knight Lv. 6.\n- Machinist: archer Lv. 6 and chemist Lv. 6.\n- Sacred Blade: black mage Lv. 5 and "
        "thief Lv. 4.\n- Seer: arithmetician Lv. 4 and mystic Lv. 4.\n\nEach shares the level and JP of its base job "
        "(knight, monk, archer, thief, arithmetician) and learns abilities of its own."),
    (3105, 1): ('An Introduction to Jobs', "Two hidden jobs open by job levels alone: the dark knight (knight Lv. 5 and "
        "black mage Lv. 5) and the onion knight (squire Lv. 4 and chemist Lv. 4).\n\nScroll down past the bottom row of "
        "the job screen to find them on its second page."),
}
TITLES = {3259: 'Winter and Summer'}   # the list entry's own title


def run(*a):
    subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


src = os.path.join(WORK, 'in'); shutil.rmtree(src, ignore_errors=True); os.makedirs(src)
for n in ('guide.en.nxd', 'guidepage.en.nxd'):
    shutil.copy(os.path.join(SRC, n), src)
db = os.path.join(WORK, 'guide.sqlite')
if os.path.exists(db): os.remove(db)
run('nxd-to-sqlite', '-i', src, '-o', db)
c = sqlite3.connect(db)
for (k, p), (title, text) in PAGES.items():
    # columns as FF16Tools names them: Unknown10 holds the page text, Unknown14 its title
    if c.execute('select 1 from "GuidePage-en" where Key=? and Key2=?', (k, p)).fetchone():
        c.execute('update "GuidePage-en" set Unknown10=?, Unknown14=? where Key=? and Key2=?', (text, title, k, p))
    else:
        c.execute('insert into "GuidePage-en" (Key, Key2, DLCFlags, Comment, IconIds, Unknown10, Unknown14) '
                  'values (?, ?, 0, NULL, \'[]\', ?, ?)', (k, p, text, title))
for k, t in TITLES.items():
    c.execute('update "Guide-en" set Title=? where Key=?', (t, k))
c.commit(); c.close()
out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
run('sqlite-to-nxd', '-i', db, '-o', out)
for d in OUTS:
    os.makedirs(d, exist_ok=True)
    for n in ('guide.en.nxd', 'guidepage.en.nxd'):
        shutil.copy(os.path.join(out, n), os.path.join(d, n))
print(f'{len(PAGES)} pages, {len(TITLES)} titles -> {", ".join(os.path.relpath(d, MOD) for d in OUTS)}')
