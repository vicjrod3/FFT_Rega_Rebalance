"""Core balance build, step 1 (3.0 core, 2026-12-29): base stats, growth, job HP multipliers, flat armor HP.

Edits the shipped tables in place (both the active FFTIVC copy and Options\\Base where one exists). Idempotent.
Numbers: balance/Regabond_balance_results_2026-12-28.xlsx (Decisions, Jobs, Armor) and research/build_plan_core.md.
Usage: python -I -X utf8 tools/core_step1.py
"""
import os, re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
ACTIVE = os.path.join(MOD, 'FFTIVC', 'tables', 'enhanced')
BASE = os.path.join(MOD, 'Options', 'Base', 'FFTIVC', 'tables', 'enhanced')
TAG = 'core 3.0 step 1'

# SpawnData rows 0-2 (male, female, Ramza). The table's own note says PA and MA come out one lower than written,
# so 7 gives the planned 6 (checked by the recruit-stats run). HP has no such note: 65.
SPAWN = {0: {'HP': 65, 'PA': 7, 'MA': 7}, 1: {'HP': 65, 'PA': 7, 'MA': 7}, 2: {'HP': 65, 'PA': 7, 'MA': 7}}

GROWTH = {'HPGrowth': 30, 'PAGrowth': 40, 'MAGrowth': 40}
# Generic jobs (Jobs tab, "HP mult proposed").
GENERIC_HP = {74: 158, 75: 102, 76: 205, 77: 158, 78: 225, 79: 116, 80: 102, 81: 102, 82: 158, 83: 130, 84: 102,
              85: 130, 86: 185, 87: 205, 88: 175, 89: 102, 90: 102, 91: 102, 92: 102, 93: 102}
# Story and special jobs: the same step the Squire takes (80 -> 158), capped at the byte limit. Logged for review.
SPECIAL_RATIO = 158 / 80


def is_monster(i): return 94 <= i <= 159 or 169 <= i <= 173


ARMOR_HP = {'Helmet': 16, 'Hat': 10, 'HairAdornment': 10, 'Armor': 36, 'Clothing': 23, 'Robe': 16}
# item id -> slot kind, from balance/equipment_audit.csv (Kind Head/Body)
import csv
KIND = {int(r['Id']): r['Category'] for r in csv.DictReader(open(os.path.join(ROOT, 'balance', 'equipment_audit.csv'), encoding='utf-8-sig'))
        if r['Kind'] in ('Head', 'Body')}


def read(p):
    raw = open(p, 'rb').read()
    bom = raw.startswith(b'\xef\xbb\xbf')
    t = raw.decode('utf-8-sig')
    return t, bom, '\r\n' in t


def write(p, t, bom, crlf):
    t = t.replace('\r\n', '\n')
    if crlf: t = t.replace('\n', '\r\n')
    open(p, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + t.encode('utf-8'))


def set_field(block, field, value, indent):
    """Sets <field>value</field> in one row block (keeps a comment after an existing value), or adds it last."""
    pat = re.compile(rf'<{field}>[^<]*</{field}>')
    if pat.search(block):
        return pat.sub(f'<{field}>{value}</{field}>', block, count=1)
    close = block.rindex('\n    </')
    return block[:close] + f'\n{indent}<{field}>{value}</{field}> <!-- {TAG} -->' + block[close:]


def edit_rows(path, row, fn, add_ids=()):
    if not os.path.exists(path): return
    t, bom, crlf = read(path)
    t = t.replace('\r\n', '\n')
    seen = set()

    def one(m):
        b = m.group(0)
        i = int(re.search(r'<Id>(\d+)</Id>', b).group(1))
        seen.add(i)
        return fn(i, b)
    t = re.sub(rf'    <{row}>\n.*?\n    </{row}>', one, t, flags=re.S)
    new = [i for i in add_ids if i not in seen]
    if new:
        rows = ''.join(fn(i, f'    <{row}>\n      <Id>{i}</Id>\n    </{row}>') + '\n' for i in sorted(new))
        t = t.replace('  </Entries>', rows + '  </Entries>', 1)
    write(path, t, bom, crlf)
    print(f'{os.path.relpath(path, MOD)}: {len(seen)} rows, {len(new)} added')


def setf(b, field, value):
    return set_field(b, field, value, '      ')


def spawn(i, b):
    for k, v in SPAWN.get(i, {}).items(): b = setf(b, k, v)
    return b


def job(i, b):
    if is_monster(i): return b
    for k, v in GROWTH.items(): b = setf(b, k, v)
    if i in GENERIC_HP:
        b = setf(b, 'HPMultiplier', GENERIC_HP[i])
    else:
        m = re.search(r'<HPMultiplier>(\d+)</HPMultiplier>([^\n]*)', b)
        if m and TAG not in m.group(2):
            b = re.sub(r'<HPMultiplier>\d+</HPMultiplier>( <!--[^\n]*-->)?',
                       f'<HPMultiplier>{min(255, round(int(m.group(1)) * SPECIAL_RATIO))}</HPMultiplier> <!-- {TAG}: was {m.group(1)} -->', b, count=1)
    return b


def armor(offset):
    def fn(i, b):
        kind = KIND.get(i + offset)
        if kind in ARMOR_HP: b = setf(b, 'HPBonus', ARMOR_HP[kind])
        return b
    return fn


for d in (ACTIVE, BASE):
    edit_rows(os.path.join(d, 'SpawnData.xml'), 'Spawn', spawn)
    edit_rows(os.path.join(d, 'JobData.xml'), 'Job', job)
edit_rows(os.path.join(ACTIVE, 'ItemArmorData.xml'), 'ItemArmor', armor(144), add_ids=[i - 144 for i in KIND if 144 <= i <= 207])
edit_rows(os.path.join(ACTIVE, 'WotLItemArmorData.xml'), 'ItemArmor', armor(0), add_ids=[i for i in KIND if i >= 292])
