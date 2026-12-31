"""Check before an install: the tables the mod rebuilds from Options/Base at start must match their live copies.

OptionFiles.PatchTable writes FFTIVC/tables/enhanced/<file> from Options/Base/... at every game start, so an edit made
only to the live copy is lost in game. With every option at its default the two copies are identical.
  python -I -X utf8 tools/check_option_bases.py     (exit 1 and a list when they differ)
"""
import filecmp, os, sys
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = os.path.join(ROOT, 'FFT.Regabonds.Rebalance')
T = os.path.join('FFTIVC', 'tables', 'enhanced')
base = os.path.join(MOD, 'Options', 'Base', T)
bad = [f for f in sorted(os.listdir(base)) if not filecmp.cmp(os.path.join(base, f), os.path.join(MOD, T, f), shallow=False)]
for f in bad: print('differs from Options/Base:', f)
print('option bases OK' if not bad else f'{len(bad)} table(s) differ')
sys.exit(1 if bad else 0)
