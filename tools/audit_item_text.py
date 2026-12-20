"""Lists items whose equip bonus differs from vanilla, with their Regabond description, to check the text still matches.
Usage: python -I tools/audit_item_text.py <item.en exported to sqlite by FF16Tools>  (run from the repo root)"""
import sys,sqlite3,xml.etree.ElementTree as ET
VAN='E:/Dev/FFT/_survey/fftivc.utility.modloader 4 1.7.5 2026-09-30T06-31Z OlNah28fZ/TableData/'
REG='FFT.Regabonds.Rebalance/FFTIVC/tables/enhanced/'
def load(p):
    try: r=ET.parse(p).getroot().find('Entries')
    except FileNotFoundError: return {}
    return {int(e.find('Id').text):{c.tag:(c.text or '').strip() for c in e if c.tag!='Id'} for e in r}
def merged(n):
    v=load(VAN+n+'.xml'); r=load(REG+n+'.xml'); out={k:dict(x) for k,x in v.items()}
    for k,x in r.items(): out.setdefault(k,{}).update(x)
    return v,out
vi,ri=merged('ItemData'); vb,rb=merged('ItemEquipBonusData')
va,ra=merged('ItemArmorData'); vs,rs=merged('ItemShieldData'); vac,rac=merged('ItemAccessoryData'); vw,rw=merged('ItemWeaponData')
c=sqlite3.connect('sys.argv[1]')
txt={k:(n,d) for k,n,d in c.execute('select Key,Name,Description from "Item-en"')}
def norm(b): return {k:v for k,v in b.items() if v not in ('0','None','false','')}
n=0
for i in sorted(ri):
    if i not in txt or not txt[i][1]: continue
    vbid=int(vi.get(i,{}).get('EquipBonusId','0') or 0); rbid=int(ri[i].get('EquipBonusId','0') or 0)
    vbon=norm(vb.get(vbid,{})) if vbid else {}; rbon=norm(rb.get(rbid,{})) if rbid else {}
    if vbon!=rbon:
        n+=1; print(f'{i} {txt[i][0]}: bonus {vbon} -> {rbon}\n    "{txt[i][1]}"')
print(n)
