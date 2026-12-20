"""Counts free slots (abilities, items, jobs, skillsets, equip-bonus and inflict-status rows). Run from the repo root
after exporting Regabond's item/ability/jobcommand.en and WotL's job.en to one sqlite (path S below)."""
import sqlite3,re,collections,xml.etree.ElementTree as ET,sys
S='C:/Users/vicjr/AppData/Local/Temp/claude/s/075449821373/scratchpad/slots/t.sqlite'
VAN='E:/Dev/FFT/_survey/fftivc.utility.modloader 4 1.7.5 2026-09-30T06-31Z OlNah28fZ/TableData/'
REG='FFT.Regabonds.Rebalance/FFTIVC/tables/enhanced/'
W='C:/Reloaded-II/Mods/WotLCharacters/TableData/'
c=sqlite3.connect(S)
def load(p):
    try: r=ET.parse(p).getroot().find('Entries')
    except (FileNotFoundError,ET.ParseError): return {}
    out={}
    for e in r:
        i=e.find('Id')
        if i is None or not (i.text or '').strip().isdigit(): continue
        out[int(i.text)]={x.tag:(x.text or '').strip() for x in e if x.tag!='Id'}
    return out
def merged(n):
    v=load(VAN+n+'.xml')
    for k,x in load(REG+n+'.xml').items(): v.setdefault(k,{}).update(x)
    return v
def blank(n): return (n or '').strip() in ('','-','?','Dummy','dummy','Unused','unused') or (n or '').strip().startswith('_')
def ranges(ids):
    ids=sorted(ids); out=[]; 
    for i in ids:
        if out and i==out[-1][1]+1: out[-1][1]=i
        else: out.append([i,i])
    return ', '.join(f'{a}' if a==b else f'{a}-{b}' for a,b in out)
res={}
for t,label in (('Ability-en','Abilities (0-511)'),('Item-en','Items (0-315)'),('Job-en','Jobs (0-173)'),('JobCommand-en','Skillsets / job commands (0-226)')):
    free=[k for k,n in c.execute(f'select Key,Name from "{t}"') if blank(n)]
    res[label]=free; print(label, len(free), ranges(free))
# equip bonus rows
items=merged('ItemData'); wi=load(W+'WotLItemData.xml')
used=set(int(x.get('EquipBonusId','0') or 0) for x in items.values())|set(int(x.get('EquipBonusId','0') or 0) for x in wi.values() if (x.get('EquipBonusId','0') or '0').isdigit())
eb=merged('ItemEquipBonusData')
def empty(x): return all(v in ('0','None','false','') for v in x.values())
free=[k for k,x in eb.items() if k not in used and empty(x) and k!=0]
print('EquipBonus rows (0-84)',len(free),ranges(free))
# item options / inflict status
M='E:/Dev/FFT/Tools/The-Ivalice-Chronicles-Mod-Studio-0.13.1/data/AbilityActionDefaults.txt'
cols=None; inf=set()
for l in open(M,encoding='utf-8'):
    if l.startswith('#columns:'): cols=l.split(':',1)[1].strip().split('|')
    elif l.strip() and not l.startswith('#'):
        p=dict(zip(cols,l.strip().split('|'))); inf.add(int(p['InflictStatus']))
wp=merged('ItemWeaponData'); ww=load(W+'WotLItemWeaponData.xml')
for x in list(wp.values())+list(ww.values()):
    if x.get('Formula','1') in ('1','5','6') and (x.get('OptionsAbilityId','0') or '0').isdigit(): inf.add(int(x.get('OptionsAbilityId','0') or 0))
opts=merged('ItemOptionsData')
free=[k for k,x in opts.items() if k not in inf and k!=0 and x.get('Effects','None') in ('None','')]
print('Inflict-status rows (0-127)',len(free),ranges(free))
unused_nonempty=[k for k,x in opts.items() if k not in inf and k!=0 and x.get('Effects','None') not in ('None','')]
print('  unused but filled',len(unused_nonempty),ranges(unused_nonempty))
st=open(VAN+'StatusEffectData.xml',encoding='utf-8').read()
print('Statuses', len(re.findall(r'<Id>',st)), re.findall(r'<Id>(\d+)</Id> <!-- ([^/>]*)',st)[:40])
