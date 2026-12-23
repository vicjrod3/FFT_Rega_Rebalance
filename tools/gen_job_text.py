"""Generates Regabond's job.en.nxd variants from WotL Restoration's job.en (the base text), so job descriptions
match the mod:
  - generic jobs (74-93) get a short "Innate: ..." sentence listing their built-in abilities,
  - Geomancer and monster families whose elements Regabond changed get a corrected element sentence.

Four variants, one per (Generic innates On/Off) x (Monster toughness Regabond/Vanilla), are written to
FFT.Regabonds.Rebalance/Options/JobText/<Innates>_<Monsters>/FFTIVC/data/enhanced/nxd/job.en.nxd.

Usage: python -I tools/gen_job_text.py <FF16Tools.CLI.exe> <WotL job.en.nxd> <vanilla TableData dir> <work dir>
"""
# 2.10.9: innates given by the DLL instead of the job table (EvasionHooks.ParryJobs: the Knight's Parry)
CODE_INNATE = {76: 'Parry'}
# 2.12.0: GeomancerInnate (weapon hits cast the tile's Geomancy), after the Innate sentence, innates On only
CODE_EXTRA = {86: 'Weapon attacks also cast the Geomancy of the tile it stands on.'}
import os
import re
import shutil
import sqlite3
import subprocess
import sys
import xml.etree.ElementTree as ET

TOOL, WOTL_JOB, VAN_DIR, WORK = sys.argv[1:5]
REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(REPO, 'FFT.Regabonds.Rebalance')
BASE_TABLES = os.path.join(MOD, 'Options', 'Base', 'FFTIVC', 'tables', 'enhanced')
ABILITY_TEXT = os.path.join(MOD, 'Options', 'Text', 'Regabond', 'FFTIVC', 'data', 'enhanced', 'nxd', 'ability.en.nxd')
GENERIC = range(74, 94)
MONSTER = set(range(94, 160)) | set(range(169, 174))
ELEMENT_WORD = {'Fire': 'fire', 'Lightning': 'lightning', 'Ice': 'ice', 'Wind': 'wind', 'Earth': 'earth',
                'Water': 'water', 'Holy': 'holy', 'Dark': 'darkness'}
ELEMENT_ORDER = ['Fire', 'Ice', 'Lightning', 'Wind', 'Earth', 'Water', 'Holy', 'Dark']
ELEMENT_FIELDS = ('AbsorbElements', 'NullifyElements', 'HalveElements', 'WeakElements')
# Performer merge (2.9.11, after anshela's Performer mod): Bard (91) and Dancer (92) become one job with both skillsets.
PERFORMER_NAME = 'Performer'
PERFORMER_DESC = ("A warrior whose voice and movements are a weapon. The performer's job command Performance holds both "
                  "the bard's songs and the dancer's dances, to support allies and hinder the enemy in battle.")
# Sentences in vanilla descriptions that state elements, to be replaced.
ELEMENT_SENTENCE = re.compile(r'\s*(?:Absorbs|Halves|Weak against|Immune to|Nullifies)[^.]*\.\s*$')


def run(*args):
    subprocess.run([TOOL, *args, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


def load(path):
    return {int(e.find('Id').text): {c.tag: c.text for c in e} for e in ET.parse(path).getroot().find('Entries')}


def merged_jobs(regabond_rows):
    van = load(os.path.join(VAN_DIR, 'JobData.xml'))
    mod = load(os.path.join(BASE_TABLES, 'JobData.xml'))
    out = {}
    for i, row in van.items():
        r = dict(row)
        if i in regabond_rows:
            r.update(mod.get(i, {}))
        out[i] = r
    return out, van


def elem_list(value):
    if not value or value == 'None':
        return []
    names = [v.strip() for v in value.split(',')]
    return [ELEMENT_WORD[n] for n in ELEMENT_ORDER if n in names]


def join(words):
    return words[0] if len(words) == 1 else ', '.join(words[:-1]) + ' and ' + words[-1]


def element_sentence(row):
    parts = []
    a, n, h, w = (elem_list(row.get(f)) for f in ELEMENT_FIELDS)
    if len(h) >= 6:
        parts.append('halves all elemental damage')
        h = []
    if a: parts.append('absorbs ' + join(a))
    if n: parts.append('is immune to ' + join(n))
    if h: parts.append('halves damage from ' + join(h))
    if w: parts.append('is weak against ' + join(w))
    if not parts:
        return ''
    text = parts[0] if len(parts) == 1 else ', '.join(parts[:-1]) + ', and ' + parts[-1]
    return text[0].upper() + text[1:] + '.'


def matchup_line(row):
    """Compact planning line for monsters (Regabond, 2026-12-21): Weak / Absorbs / Immune / Halves / Status immune."""
    a, n, h, w = (elem_list(row.get(f)) for f in ELEMENT_FIELDS)
    cap = lambda l: ', '.join(x.capitalize() for x in l)
    parts = []
    if w: parts.append('Weak: ' + cap(w) + '.')
    if a: parts.append('Absorbs: ' + cap(a) + '.')
    if n: parts.append('Immune: ' + cap(n) + '.')
    if h: parts.append('Halves: ' + ('all elements' if len(h) >= 6 else cap(h)) + '.')
    st = [x.strip() for x in (row.get('ImmuneStatus') or '').split(',') if x.strip() and x.strip() != 'None']
    st = [x for x in st if x not in ('Float', 'Vampire', 'Crystal', 'Chest', 'Charging', 'Jumping', 'Performing', 'Defending', 'Reraise')]
    if st: parts.append('Never: ' + ', '.join(st) + '.')
    return ' '.join(parts)


def main():
    os.makedirs(WORK, exist_ok=True)
    # Base text: WotL's job.en
    src = os.path.join(WORK, 'src'); shutil.rmtree(src, ignore_errors=True); os.makedirs(src)
    shutil.copy(WOTL_JOB, src)
    base_db = os.path.join(WORK, 'wotl_job.sqlite')
    if os.path.exists(base_db): os.remove(base_db)
    run('nxd-to-sqlite', '-i', src, '-o', base_db)
    # Ability names: Regabond's ability text
    ab = os.path.join(WORK, 'ab'); shutil.rmtree(ab, ignore_errors=True); os.makedirs(ab)
    shutil.copy(ABILITY_TEXT, ab)
    ab_db = os.path.join(WORK, 'ability.sqlite')
    if os.path.exists(ab_db): os.remove(ab_db)
    run('nxd-to-sqlite', '-i', ab, '-o', ab_db)
    names = dict(sqlite3.connect(ab_db).execute('select Key, Name from "Ability-en"'))

    texts = dict(sqlite3.connect(base_db).execute('select Key, Description from "Job-en"'))
    texts[91] = texts[92] = PERFORMER_DESC
    longest = max(len(t or '') for t in texts.values())
    report = []
    for innates in ('On', 'Off'):
        for monsters in ('Regabond', 'Vanilla'):
            regabond_rows = set()
            if innates == 'On': regabond_rows |= set(GENERIC)
            if monsters == 'Regabond': regabond_rows |= MONSTER
            # Geomancer's element change belongs to the generic job row set (combat pacing doesn't touch elements).
            regabond_rows.add(86)
            jobs, van = merged_jobs(regabond_rows)
            new = {}
            for i in GENERIC:
                desc = texts[i]
                if i == 86 or any(jobs[i].get(f) != van[i].get(f) for f in ELEMENT_FIELDS):
                    s = element_sentence(jobs[i])
                    if s: desc = desc.rstrip() + ' ' + s
                src_row = jobs[i] if innates == 'On' else van[i]  # innates Off: the DLL restores vanilla innates
                innate = [names.get(int(src_row[f'InnateAbilityId{k}']), '?') for k in range(1, 5)
                          if src_row.get(f'InnateAbilityId{k}') not in (None, '0')]
                if innates == 'On' and i in CODE_INNATE: innate.append(CODE_INNATE[i])
                if innate:
                    desc = desc.rstrip() + ' Innate: ' + ', '.join(innate) + '.'
                if innates == 'On' and i in CODE_EXTRA:
                    desc = desc.rstrip() + ' ' + CODE_EXTRA[i]
                new[i] = desc
            for i in sorted(MONSTER):
                if i not in texts or i not in jobs:
                    continue
                if i not in range(94, 142) and i not in range(169, 174):
                    continue  # bosses/guest jobs
                base = ELEMENT_SENTENCE.sub('', texts[i]).rstrip()
                s = matchup_line(jobs[i])
                new[i] = base + ('\n' + s if s else '')
            name = f'{innates}_{monsters}'
            db = os.path.join(WORK, name + '.sqlite')
            shutil.copy(base_db, db)
            c = sqlite3.connect(db)
            for i, d in new.items():
                c.execute('update "Job-en" set Description=? where Key=?', (d, i))
            c.execute('update "Job-en" set Name=? where Key in (91, 92)', (PERFORMER_NAME,))
            c.commit(); c.close()
            out = os.path.join(MOD, 'Options', 'JobText', name, 'FFTIVC', 'data', 'enhanced', 'nxd')
            os.makedirs(out, exist_ok=True)
            run('sqlite-to-nxd', '-i', db, '-o', out)
            too_long = [(i, len(d)) for i, d in new.items() if len(d) > max(longest, 240)]
            report.append((name, len(new), max(len(d) for d in new.values()), too_long))
            if name == 'On_Regabond':
                for i in (74, 76, 80, 86, 88, 91, 92, 97, 112, 128):
                    if i in new: print(f'  {i}: {new[i]}')
    print('longest base description:', longest)
    for r in report:
        print('variant', r[0], 'changed', r[1], 'max length', r[2], 'over the longest base:', r[3] or 'none')


main()
