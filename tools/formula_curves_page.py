"""Builds balance/formula_curves.html, a shareable page of before/after line charts with filters, from
balance/formula_curves.csv (written by tools/formula_curves.py). Run that first, then this.
Usage: python -I -X utf8 tools/formula_curves_page.py"""
import csv, json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'balance', 'formula_curves.csv')
OUT = os.path.join(ROOT, 'balance', 'formula_curves.html')

series = {}
for r in csv.DictReader(open(SRC, encoding='utf-8')):
    k = (r['ability'], r['user'])
    s = series.setdefault(k, {'a': r['ability'], 'u': r['user'], 'c': r['category'], 'k': r['kind'], 'fo': r['formula_old'],
                              'fn': r['formula_new'], 'L': [], 'o': [], 'n': [], 'hp': [], 'oh': [], 'nh': [], 'atk': [], 'or': [], 'nr': []})
    s['L'].append(int(r['level']))
    for key, col in (('o', 'old'), ('n', 'new'), ('hp', 'target_hp'), ('oh', 'old_hits'), ('nh', 'new_hits'), ('atk', 'normal_attack'),
                     ('or', 'old_ratio_vs_attack'), ('nr', 'new_ratio_vs_attack')):
        s[key].append(float(r[col]))
data = json.dumps(list(series.values()), separators=(',', ':'))

PAGE = r'''<!DOCTYPE html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Regabond damage curves</title>
<meta name="claude:search" content="Before and after comparison of damage and healing for a Final Fantasy Tactics balance mod, level 1 to 99. Line charts per ability show old and new numbers, hits to KO a same-level Squire and the ratio to a normal attack, with filters by category, job, kind and ability. A balance review sheet for judging time-to-kill.">
<link rel="preconnect" href="https://fonts.googleapis.com"><link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Inter:wght@400;600&family=Source+Serif+4:opsz,wght@8..60,600&display=swap">
<style>
:root{color-scheme:light dark;--bg:light-dark(#fff,#10191e);--ink:light-dark(#121212,#e9eef0);--mute:light-dark(#5b6670,#9aa8b0);--red:#e3120b;--slate:light-dark(#2e6f8e,#7fb8d4);--panel:light-dark(#e3ecf0,#18262d);--rule:light-dark(#c9d3d8,#2b3b43);--old:light-dark(#9aa3a8,#6d7a81)}
:root[data-theme=light]{color-scheme:light}:root[data-theme=dark]{color-scheme:dark}
*{box-sizing:border-box;min-width:0}
body{margin:0;background:var(--bg);color:var(--ink);font:16px/1.55 Inter,system-ui,sans-serif;overflow-x:clip}
.wrap{max-width:1240px;margin:0 auto;padding:0 16px}
.tab{background:var(--red);color:#fff;display:inline-block;padding:6px 14px;font-weight:600;font-size:14px}
h1{font:600 clamp(32px,5vw,50px)/1.05 "Source Serif 4",Georgia,serif;margin:18px 0 10px}
h2{font:600 26px/1.15 "Source Serif 4",Georgia,serif;margin:0 0 6px}
p{max-width:70ch;margin:0 0 12px}.mute{color:var(--mute);font-size:14px}
.figs{display:grid;grid-template-columns:repeat(auto-fit,minmax(200px,1fr));gap:0;border-top:2px solid var(--ink);margin:18px 0}
.fig{padding:14px 16px 14px 0;border-bottom:1px solid var(--rule)}.fig b{display:block;font:600 40px/1.1 "Source Serif 4",serif}.fig b.red{color:var(--red)}
.ctl{background:var(--panel);padding:14px 16px;display:grid;grid-template-columns:repeat(auto-fit,minmax(170px,1fr));gap:12px;margin:0 0 6px}
label{display:block;font-size:13px;color:var(--mute);font-weight:600}
select,input[type=search]{width:100%;font:16px Inter,sans-serif;min-height:44px;padding:6px 8px;border:1px solid var(--rule);background:var(--bg);color:var(--ink);border-radius:4px}
.seg{display:flex;flex-wrap:wrap;gap:4px}.seg button{min-height:44px;flex:1 1 auto;font:600 14px Inter,sans-serif;border:1px solid var(--rule);background:var(--bg);color:var(--ink);border-radius:4px;padding:0 10px;cursor:pointer}
.seg button[aria-pressed=true]{background:var(--slate);border-color:var(--slate);color:#fff}
button:focus-visible,select:focus-visible,input:focus-visible{outline:3px solid var(--red);outline-offset:2px}
.big{border-top:2px solid var(--ink);margin-top:22px;padding-top:12px}
.key{display:flex;flex-wrap:wrap;gap:6px 16px;font-size:14px;margin:6px 0}.key i{display:inline-block;width:22px;height:0;border-top:3px solid;vertical-align:middle;margin-right:6px}
.grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(min(100%,340px),1fr));gap:0 24px}
.card{border-top:1px solid var(--rule);padding:12px 0 8px}.card h3{font:600 16px/1.3 Inter,sans-serif;margin:0}.card .f{font-size:13px;color:var(--mute);margin:2px 0 4px}
svg{display:block;width:100%;overflow:visible}svg text{fill:var(--mute);font:12px Inter,sans-serif}
.tip{position:fixed;pointer-events:none;background:var(--ink);color:var(--bg);font-size:13px;padding:6px 9px;border-radius:4px;display:none;z-index:9;max-width:260px}
table{border-collapse:collapse;width:100%;font-size:14px}th,td{text-align:right;padding:6px 8px;border-bottom:1px solid var(--rule);white-space:nowrap}th{font-size:13px;color:var(--mute)}td.name,th.name{text-align:left;white-space:normal}
.scroll{overflow-x:auto}.up{color:var(--red)}.empty{padding:30px 0;color:var(--mute)}
footer{margin:30px 0 40px;border-top:2px solid var(--ink);padding-top:12px}
@media(max-width:600px){table{font-size:13px}.scroll .name{position:sticky;inset-inline-start:0;min-width:36vw;background:var(--bg)}}
</style></head><body><div class="wrap">
<span class="tab">Regabond Rebalance · formula pass</span>
<h1 id="head">Damage formulas, before and after</h1>
<p id="lede">Every ability changed in the 2026-12-30 formula pass, from level 1 to 99, against a same-level Squire. Grey dashed lines are before; coloured lines are after.</p>
<div class="figs" id="figs"></div>

<div class="ctl" id="filters">
 <div><label for="cat">Category</label><select id="cat"><option value="">All</option></select></div>
 <div><label for="usr">Job or user</label><select id="usr"><option value="">All</option></select></div>
 <div><label for="kind">Kind</label><select id="kind"><option value="">Damage and heals</option><option value="damage">Damage</option><option value="heal">Heals</option></select></div>
 <div><label for="q">Ability</label><input id="q" type="search" placeholder="Search, e.g. Jump"></div>
 <div style="grid-column:1/-1"><label>Show</label><div class="seg" id="metric">
  <button data-m="hits" aria-pressed="true">Hits to KO / hits healed</button><button data-m="ratio" aria-pressed="false">Ratio to a normal attack</button><button data-m="amt" aria-pressed="false">Damage or heal amount</button></div></div>
 <div style="grid-column:1/-1"><label>Lines</label><div class="seg" id="lines">
  <button data-l="both" aria-pressed="true">Before and after</button><button data-l="new" aria-pressed="false">After only</button><button data-l="old" aria-pressed="false">Before only</button></div></div>
</div>
<div class="key" id="key"></div>

<section class="big" id="overlay"><h2 id="ovh">All filtered abilities on one chart</h2><p class="mute" id="ovp"></p><svg id="ov"></svg></section>
<section class="big" id="each"><h2>Each ability</h2><p class="mute" id="eachp"></p><div class="grid" id="grid"></div></section>
<section class="big" id="tablesec"><h2>Numbers at a level</h2>
 <div style="max-width:260px;margin:6px 0 10px"><label for="lv">Level</label><select id="lv"></select></div>
 <div class="scroll"><table id="tbl"><thead><tr><th class="name">Ability</th><th class="name">User</th><th>Before</th><th>After</th><th>Hits before</th><th>Hits after</th><th>Ratio before</th><th>Ratio after</th></tr></thead><tbody></tbody></table></div></section>
<footer><h2>How these numbers were made</h2>
<p>These come from a stat model, not from the game: raw PA and MA of 10 at Lv30 and 13 at Lv50 before the job multiplier, Brave 70, Faith 65 on both sides, a same-level weapon (WP 10 at Lv30, 14 at Lv50) and the mod's ×0.65 damage scaling. The target is a same-level Squire with level-appropriate armour (231 HP at Lv30, 298 at Lv50). One "hit" of healing is a sixth of that HP. Random-hit abilities use their average. The full list of assumptions and job multipliers is in balance/formula_curves_assumptions.md in the mod's repository; the data is balance/formula_curves.csv.</p>
<p class="mute">The mod's pacing target: a normal attack takes about 6 hits to KO a same-level unit; heals undo 1.5 to 2 hits. The shaded band on hit charts is 3 to 9 hits.</p></footer>
</div><div class="tip" id="tip"></div>
<script>
{
const D=__DATA__;
const $=i=>document.getElementById(i),esc=s=>String(s).replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'})[c]);
const PAL=['#e3120b','#2e6f8e','#d08a00','#3f8f4f','#8a4fb5','#c2477a','#1d9aa5','#6b6f20'];
const st={m:'hits',l:'both'};
const opts=(id,vals)=>{$(id).insertAdjacentHTML('beforeend',vals.map(v=>`<option>${esc(v)}</option>`).join(''))};
opts('cat',[...new Set(D.map(d=>d.c))].sort());opts('usr',[...new Set(D.map(d=>d.u))].sort());
$('lv').innerHTML=D[0].L.map(l=>`<option${l===30?' selected':''}>${l}</option>`).join('');
const at=(d,l)=>d.L.indexOf(l);
// headline figures, worked out from the data
{const dm=D.filter(d=>d.k==='damage'&&!(d.fo===d.fn||d.fn==='same')),i30=at(D[0],30);
 const fast=k=>dm.filter(d=>d[k][i30]<3).length,band=k=>dm.filter(d=>d[k][i30]>=3&&d[k][i30]<=9).length;
 const heals=D.filter(d=>d.k==='heal'),hb=heals.filter(d=>d.nh[i30]>=1.5&&d.nh[i30]<=2.5).length;
 $('head').textContent=`At Lv30, ${fast('oh')} of ${dm.length} changed damage abilities used to KO in under 3 hits; now ${fast('nh')} do`;
 $('figs').innerHTML=[[`${fast('oh')} → ${fast('nh')}`,'changed damage abilities that KO a same-level Squire in under 3 hits at Lv30',1],
  [`${band('oh')} → ${band('nh')}`,'land in the 3 to 9 hit band at Lv30',0],[`${hb} of ${heals.length}`,'heals restore 1.5 to 2.5 hits at Lv30 after the pass',0],
  [`${D.length}`,'abilities and baselines charted, Lv1 to 99',0]].map(([b,t,r])=>`<div class="fig"><b class="${r?'red':''}">${esc(b)}</b>${esc(t)}</div>`).join('')}
const filt=()=>{const c=$('cat').value,u=$('usr').value,k=$('kind').value,q=$('q').value.trim().toLowerCase();
 return D.filter(d=>(!c||d.c===c)&&(!u||d.u===u)&&(!k||d.k===k)&&(!q||d.a.toLowerCase().includes(q)||d.u.toLowerCase().includes(q)))};
const val=(d,w)=>st.m==='hits'?d[w==='o'?'oh':'nh']:st.m==='ratio'?d[w==='o'?'or':'nr']:d[w];
const unit=()=>st.m==='hits'?'hits':st.m==='ratio'?'× attack':'HP';
const ylab=d=>st.m==='hits'?(d&&d.k==='heal'?'hits healed':'hits to KO'):st.m==='ratio'?'ratio to a normal attack':'damage / heal';
const tip=$('tip');
function chart(svg,list,h,small){
 const W=svg.clientWidth||320,H=h,m={l:40,r:small?8:12,t:10,b:28};svg.setAttribute('viewBox',`0 0 ${W} ${H}`);svg.setAttribute('height',H);
 const L=D[0].L,x=l=>m.l+(l-1)/98*(W-m.l-m.r);let ys=[];
 list.forEach(d=>{if(st.l!=='new')ys.push(...val(d,'o'));if(st.l!=='old')ys.push(...val(d,'n'))});
 let ymax=Math.max(1,...ys);if(st.m==='hits'){ymax=Math.min(Math.max(ymax,10),30)}ymax*=1.05;
 const y=v=>m.t+(1-Math.min(v,ymax)/ymax)*(H-m.t-m.b);
 const ticks=[0,.25,.5,.75,1].map(f=>f*ymax);let g='';
 if(st.m==='hits'&&list.some(d=>d.k==='damage'))g+=`<rect x="${m.l}" y="${y(9)}" width="${W-m.l-m.r}" height="${y(3)-y(9)}" fill="var(--panel)"/>`;
 if(st.m==='ratio')g+=`<line x1="${m.l}" x2="${W-m.r}" y1="${y(1)}" y2="${y(1)}" stroke="var(--rule)" stroke-dasharray="2 3"/>`;
 g+=ticks.map(t=>`<line x1="${m.l}" x2="${W-m.r}" y1="${y(t)}" y2="${y(t)}" stroke="var(--rule)" stroke-width=".5"/><text x="${m.l-6}" y="${y(t)+4}" text-anchor="end">${t>=100?Math.round(t):+t.toFixed(t<10?1:0)}</text>`).join('');
 g+=[1,25,50,75,99].map(l=>`<text x="${x(l)}" y="${H-8}" text-anchor="middle">Lv${l}</text>`).join('');
 const path=a=>a.map((v,i)=>`${i?'L':'M'}${x(L[i]).toFixed(1)},${y(v).toFixed(1)}`).join('');
 list.forEach((d,j)=>{const col=list.length===1?'var(--red)':PAL[j%PAL.length];
  if(st.l!=='new')g+=`<path d="${path(val(d,'o'))}" fill="none" stroke="${list.length===1?'var(--old)':col}" stroke-width="2" stroke-dasharray="5 4" opacity="${list.length===1?1:.55}"/>`;
  if(st.l!=='old')g+=`<path d="${path(val(d,'n'))}" fill="none" stroke="${col}" stroke-width="2.5"/>`});
 g+=`<line class="cur" x1="0" x2="0" y1="${m.t}" y2="${H-m.b}" stroke="var(--ink)" stroke-width="1" opacity="0"/>`;
 svg.innerHTML=g;
 svg.onpointermove=e=>{const r=svg.getBoundingClientRect(),px=(e.clientX-r.left)*W/r.width;let i=0,b=1e9;L.forEach((l,k)=>{const dd=Math.abs(x(l)-px);if(dd<b){b=dd;i=k}});
  const c=svg.querySelector('.cur');c.setAttribute('x1',x(L[i]));c.setAttribute('x2',x(L[i]));c.setAttribute('opacity',.4);
  const f=v=>st.m==='amt'?Math.round(v):v.toFixed(2);
  tip.innerHTML=`<b>Lv${L[i]}</b>`+list.slice(0,8).map(d=>`<br>${esc(d.a)}${list.length>1?' ('+esc(d.u)+')':''}: ${st.l!=='new'?f(val(d,'o')[i]):''}${st.l==='both'?' → ':''}${st.l!=='old'?f(val(d,'n')[i]):''} ${unit()}`).join('')+(list.length>8?`<br>+${list.length-8} more`:'');
  tip.style.display='block';const tw=tip.offsetWidth;tip.style.left=Math.min(e.clientX+14,innerWidth-tw-8)+'px';tip.style.top=(e.clientY+14)+'px'};
 svg.onpointerleave=()=>{tip.style.display='none';const c=svg.querySelector('.cur');if(c)c.setAttribute('opacity',0)};
}
function draw(){
 const list=filt();
 $('key').innerHTML=st.l==='old'?'<span><i style="border-color:var(--old);border-top-style:dashed"></i>Before</span>':st.l==='new'?'<span><i style="border-color:var(--red)"></i>After</span>':'<span><i style="border-color:var(--old);border-top-style:dashed"></i>Before (dashed)</span><span><i style="border-color:var(--red)"></i>After (solid)</span>';
 const ov=list.slice(0,8);$('ovh').textContent=list.length?`${ov.length===list.length?'All':'First '+ov.length+' of'} ${list.length} filtered abilities on one chart`:'No ability matches these filters';
 $('ovp').textContent=list.length>8?'Narrow the filters to compare fewer abilities on one chart; each ability also has its own chart below.':`Y axis: ${ylab(list[0])}. Point at a chart to read values.`;
 $('ov').style.display=list.length?'block':'none';if(list.length)chart($('ov'),ov,320,false);
 $('eachp').textContent=`${list.length} charts. Y axis: ${st.m==='hits'?'hits to KO (heals: hits healed)':ylab()}.`;
 $('grid').innerHTML=list.length?list.map((d,i)=>`<div class="card"><h3>${esc(d.a)} <span class="mute">· ${esc(d.u)}</span></h3><div class="f">${esc(d.fo)} → ${esc(d.fn)}</div><svg data-i="${i}"></svg></div>`).join(''):'<p class="empty">No ability matches these filters.</p>';
 $('grid').querySelectorAll('svg').forEach(s=>chart(s,[list[+s.dataset.i]],170,true));
 const lv=+$('lv').value,i=at(D[0],lv),f=v=>Math.round(v),g=v=>v.toFixed(2);
 $('tbl').tBodies[0].innerHTML=list.map(d=>`<tr><td class="name">${esc(d.a)}</td><td class="name">${esc(d.u)}</td><td>${f(d.o[i])}</td><td>${f(d.n[i])}</td><td>${g(d.oh[i])}</td><td>${g(d.nh[i])}</td><td>${g(d.or[i])}</td><td>${g(d.nr[i])}</td></tr>`).join('');
}
['cat','usr','kind','lv'].forEach(id=>$(id).addEventListener('change',draw));$('q').addEventListener('input',draw);
for(const [id,k] of [['metric','m'],['lines','l']])$(id).addEventListener('click',e=>{const b=e.target.closest('button');if(!b)return;st[k]=b.dataset[k];$(id).querySelectorAll('button').forEach(x=>x.setAttribute('aria-pressed',x===b));draw()});
let rt,lw=document.body.clientWidth;const ro=new ResizeObserver(()=>{const w=document.body.clientWidth;if(w===lw)return;lw=w;clearTimeout(rt);rt=setTimeout(draw,120)});ro.observe(document.body);
draw();
}
</script>
<script type="module">const h=self.claude?.hot,$=i=>document.getElementById(i),v=e=>/checkbox|radio/.test(e.type)?e.checked:e.value,was={},t={},L=new Promise(r=>addEventListener('DOMContentLoaded',r)).then(()=>document.querySelectorAll('input,textarea,select').forEach(e=>{if(/^[cr]|-o/.test(e.type)||!/[^a-z](file|select-m.*|pass(wd|words?|code|phrase|port)?|pwd|[a-z]*(secret|token)|(api|private)[\W_]*keys?|cc(n.*)?|(credit|debit)?card(n.*)?|cv[vc]|security[\W_]*(code|num.*)|ssn|iban|pin(code)?|t?otp|(account|routing)[\W_]*n(um(ber)?|o)|one-time)[^a-z]/i.test(['',e.type,e.id,e.name,e.autocomplete,e.ariaLabel,e.placeholder,e.labels?.[0]?.textContent,''].join().replace(/[A-Z]+/g,c=>' '+c)))was[e.id]=v(e)}));let n=0;for(const x of['keydown','pointerdown'])addEventListener(x,e=>e.isTrusted&&(n=0),true);addEventListener('input',e=>{t[e.target.id]=1;h?.snapshot(()=>({_:Object.keys(t).filter(i=>i in was&&$(i)).map(i=>[i,was[i],v($(i))]),n:n+1}))},true);h?.ready(async d=>{await L;if((n=d.n|0)<9)d._?.forEach(([i,a,b])=>{const e=$(i),c=e&&v(e);if(e&&was[i]===a&&c!==b)if(b===!!b)e.click();else if(e.value=b,e.value!==b)e.value=c;else for(const x of['input','change'])e.dispatchEvent(new Event(x,{bubbles:true}))})})</script>
</body></html>'''

open(OUT, 'w', encoding='utf-8', newline='\n').write(PAGE.replace('__DATA__', data))
print(OUT, len(series), 'series')
