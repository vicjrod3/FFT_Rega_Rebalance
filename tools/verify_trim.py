"""Apply trimmed over vanilla, compare with applying full over vanilla. usage: verify.py FULL TRIM VANILLA"""
import sys, re
from pathlib import Path
from lxml import etree
full, trim, van = map(Path, sys.argv[1:4])
sys.path.insert(0, "/tmp/scripts")
def norm(t):
    t=(t or "").strip()
    if re.fullmatch(r"-?\d+",t): return int(t)
    if "," in t or re.fullmatch(r"[A-Za-z_][A-Za-z0-9_ ]*",t): return frozenset(x.strip() for x in t.split(",") if x.strip())-{"None"}
    return t
def load(p):
    r=etree.parse(str(p),etree.XMLParser(remove_comments=True)).getroot()
    return {e.findtext("Id").strip():{c.tag:norm(c.text) for c in e if isinstance(c.tag,str)} for e in r.find("Entries") if isinstance(e.tag,str)}
bad=0
for f in sorted(full.glob("*.xml")):
    base=load(van/f.name)
    a={k:dict(v) for k,v in base.items()}; b={k:dict(v) for k,v in base.items()}
    for k,v in load(f).items(): a.setdefault(k,{}).update(v)
    for k,v in load(trim/f.name).items(): b.setdefault(k,{}).update(v)
    ok = a==b; bad += not ok
    print(f.name, "identical" if ok else "MISMATCH")
sys.exit(bad)
