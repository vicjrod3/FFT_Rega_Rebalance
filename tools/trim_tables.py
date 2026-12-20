"""Trim full-table XMLs to only fields that differ from vanilla. usage: trim.py MODDIR VANILLADIR OUTDIR"""
import sys, re
from pathlib import Path
from lxml import etree
mod, van, out = map(Path, sys.argv[1:4]); out.mkdir(parents=True, exist_ok=True)
EXTEND = ("ExtendAbilityIdFlagBits", "ExtendReactionSupportMovementIdFlagBits")
def norm(t):
    t = (t or "").strip()
    if re.fullmatch(r"-?\d+", t): return ("n", int(t))
    if "," in t or re.fullmatch(r"[A-Za-z_][A-Za-z0-9_ ]*", t):
        s = frozenset(x.strip() for x in t.split(",") if x.strip())
        return ("s", s - {"None"})
    return ("t", t)
def entries(root):
    return root.find("Entries")
def vanilla_map(p):
    r = etree.parse(str(p), etree.XMLParser(remove_comments=True)).getroot()
    d = {}
    for e in entries(r):
        if not isinstance(e.tag, str): continue
        d[e.findtext("Id").strip()] = {c.tag: c.text for c in e if isinstance(c.tag, str)}
    return d
def inline_comment(el):
    n = el.getnext()
    if n is not None and not isinstance(n.tag, str) and "\n" not in (el.tail or ""):
        return " <!--" + n.text + "-->"
    return ""
report = []
for f in sorted(mod.glob("*.xml")):
    raw = f.read_text(encoding="utf-8-sig")
    root = etree.fromstring(raw.encode("utf-8"))
    header = re.search(r"<!--.*?-->", raw, re.S)
    vm = vanilla_map(van / f.name)
    lines = ['<?xml version="1.0" encoding="utf-8"?>', ""]
    if header: lines += [header.group(0), ""]
    lines += [f"<{root.tag}>", f"  <Version>{root.findtext('Version').strip()}</Version>", "  <Entries>"]
    kept_e = kept_f = tot_e = 0
    for e in entries(root):
        if not isinstance(e.tag, str): continue
        tot_e += 1
        eid = e.findtext("Id").strip(); v = vm.get(eid, {})
        kids = [c for c in e if isinstance(c.tag, str)]
        changed = [c for c in kids if c.tag != "Id" and (c.tag not in v or norm(c.text) != norm(v[c.tag]))]
        if not changed: continue
        tags = {c.tag for c in changed}
        if any(t.startswith(("AbilityId", "ReactionSupportMovementId")) for t in tags):
            tags |= {c.tag for c in kids if c.tag in EXTEND}   # loader needs these before the ids
        kept_e += 1
        lines.append(f"    <{e.tag}>")
        for c in kids:
            if c.tag == "Id" or c.tag in tags:
                if c.tag != "Id" and c.tag not in EXTEND: kept_f += 1
                lines.append(f"      <{c.tag}>{(c.text or '').strip()}</{c.tag}>{inline_comment(c)}")
        lines.append(f"    </{e.tag}>")
    lines += ["  </Entries>", f"</{root.tag}>", ""]
    (out / f.name).write_text("\n".join(lines), encoding="utf-8")
    report.append(f"{f.name}: {tot_e} entries -> {kept_e} entries, {kept_f} changed fields")
print("\n".join(report))
