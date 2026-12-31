"""Plans the Job Tree arrows JobTreePanels.cs adds (NewArrows) and draws a preview (Regabond 2026-12-31).
Reads the stock layout ffto_job_tree.uib (Mod Studio's unpacked copy, read only; the format as skeewirt/fft-tic-reference
describes it, CC BY 4.0: UiLayoutFile), lays each arrow shape out by its pieces' pins (block +0x18: one byte each for left,
top, right, bottom), and draws the panels, the stock arrows (grey, the three hidden stale ones left out) and the new ones
(red) into a PNG. Prints the NewArrows table (place, size, turn) for JobTreePanels.cs.
Usage: python -I -X utf8 tools/job_tree_arrows.py <out.png>   (needs Pillow)"""
import math, struct, sys
from PIL import Image, ImageDraw
UIB = r'E:\Dev\FFT\Tools\The-Ivalice-Chronicles-Mod-Studio-0.13.1\local_data\UnpackedGame\ui\ffto\unit\ffto_job_tree.uib'
d = open(UIB, 'rb').read()
I=lambda o:struct.unpack_from('<i',d,o)[0]
F=lambda o:struct.unpack_from('<f',d,o)[0]
def S(o): e=d.find(b'\0',o); return d[o:e].decode('latin1')
toc=I(0x2c); co=toc+I(toc+4); cn=I(toc+8)
def rd(o):
    t=I(o); blk=o+I(o+0x4C); f=I(blk+0x18)
    n=dict(t=t,name=S(o+I(o+4)),x=I(o+8),y=I(o+12),rot=F(o+0x10),sx=F(o+0x14),sy=F(o+0x18),w=I(o+0x44),h=I(o+0x48),
           pins=[(f>>(8*i))&1 for i in range(4)],ref=S(o+I(o+0x70)) if t==10 else '',kids=[])
    if t==1:
        tb=o+I(o+0x90)
        n['kids']=[rd(tb+I(tb+4*i)) for i in range(I(o+0x94))]
    return n
comps={}
for c in range(cn):
    r=co+0x40*c; nm=S(r+I(r)); tb=r+I(r+16)
    comps[nm]=dict(w=I(r+4),h=I(r+8),nodes=[rd(tb+I(tb+4*i)) for i in range(I(r+20))])
def shape_rects(ref,W,H):
    """parts of a Line component sized W x H, in its local coords: list of (x0,y0,x1,y1,name)"""
    c=comps[ref]; out=[]
    def lay(n,pw,ph,bw,bh,ox,oy):
        L,T,R,B=n['pins']
        if L and R: x0=n['x']; x1=pw-(bw-(n['x']+n['w']))
        elif R: x1=pw-(bw-(n['x']+n['w'])); x0=x1-n['w']
        else: x0=n['x']; x1=x0+n['w']
        if T and B: y0=n['y']; y1=ph-(bh-(n['y']+n['h']))
        elif B: y1=ph-(bh-(n['y']+n['h'])); y0=y1-n['h']
        else: y0=n['y']; y1=y0+n['h']
        if n['t']==1:
            for k in n['kids']: lay(k,x1-x0,y1-y0,n['w'],n['h'],ox+x0,oy+y0)
        else: out.append((ox+x0,oy+y0,ox+x1,oy+y1,n['name']))
    for n in c['nodes']: lay(n,W,H,c['w'],c['h'],0,0)
    return out
def xform(x,y,w,h,rot,sx,sy,px,py):
    cx,cy=w//2,h//2
    def f(vx,vy):
        a=(vx-cx)*sx; b=(vy-cy)*sy
        c_,s_=math.cos(rot),math.sin(rot)
        return (a*c_-b*s_+cx+x, a*s_+b*c_+cy+y)
    return f
jt=comps['JobTree']['nodes'][0]
panels={k['name']:(k['x'],k['y']) for k in jt['kids'] if k['t']==10}
arrows=[k for k in jt['kids'][-1]['kids']]
def draw(new, out, hide=()):
    im=Image.new('RGB',(1920,1080),(40,36,30)); g=ImageDraw.Draw(im)
    for nm,(x,y) in panels.items():
        g.ellipse((x-24,y+64,x+86,y+112),fill=(90,80,60)); g.rectangle((x+4,y-4,x+60,y+86),fill=(120,110,90))
        g.text((x+4,y+30),nm[:9],fill=(255,255,255))
    def one(a,col,headcol):
        f=xform(a['x'],a['y'],a['w'],a['h'],a['rot'],a['sx'],a['sy'],0,0)
        for x0,y0,x1,y1,pn in shape_rects(a['ref'],a['w'],a['h']):
            pts=[f(x0,y0),f(x1,y0),f(x1,y1),f(x0,y1)]
            if pn in('Image05','Image17'):
                g.polygon(pts,outline=headcol,fill=headcol)
            else:
                # draw a 6px core line in the middle of the strip
                g.polygon(pts,outline=col)
    for a in arrows:
        if a['name'] in hide: continue
        one(a,(200,200,200),(230,230,120))
    for a in new: one(a,(255,80,80),(255,150,60))
    im.save(out)
import math
PI2=math.pi/2
def M(rot,sx,sy,v,c):
    a=(v[0]-c[0])*sx; b=(v[1]-c[1])*sy
    return (a*math.cos(rot)-b*math.sin(rot)+c[0], a*math.sin(rot)+b*math.cos(rot)+c[1])
def place(w,h,rot,sx,sy,local,target):
    c=(w//2,h//2); p=M(rot,sx,sy,local,c)
    return (round(target[0]-p[0]), round(target[1]-p[1]))
NEW=[]
def add(name,ref,model,code,x,y,w,h,rot=0.0,sx=1.0,sy=1.0):
    NEW.append(dict(name=name,ref=ref,model=model,code=code,x=x,y=y,w=w,h=h,rot=rot,sx=sx,sy=sy))
# 1 Black -> Summoner: U opening left (LineBottomRightTop transposed), right of the column
w,h=416,18; x,y=place(w,h,PI2,1,-1,(w-3,-20),(1708,777))
add('LineBlackSummoner','LineBottomRightTop','LineDragoonMime',2,x,y,w,h,PI2,1,-1)
# 2 White -> Orator: U opening right (LineBottomRightTop rotated +90), left of the column
w,h=416,18; x,y=place(w,h,PI2,1,1,(w-3,-20),(1198,777))
add('LineWhiteOrator','LineBottomRightTop','LineDragoonMime',1,x,y,w,h,PI2,1,1)
# 3 Knight -> Dragoon: down from Knight's base, then left into Dragoon's right side
x2,top,tip,hc=611,366,487,905
add('LineKnightDragoon','LineBottomLeft','LineOratorMime',3,tip+20,top,x2-(tip+20),hc+3-top)
# 4 Monk -> Ninja: down from Monk's base, then left into Ninja's right side (above Geomancer's arrow)
x2,top,tip,hc=632,568,487,655
add('LineMonkNinja','LineBottomLeft','LineOratorMime',1,tip+20,top,x2-(tip+20),hc+3-top)
# 5 Archer -> Samurai: B piece (LvNN, code 5) from Archer to under Knight's base; A piece Knight-base -> Samurai right side
add('LineArcherLv02','LineRight','LineThiefNinja',5,267,348,600-267,10)
x0,top,x2,hc=912,348,940,888
add('LineArcherSamurai','LineRightBottomLeft','LineKnightSamurai',2,x0,top,x2-x0,hc+13-top-0)
# 6 Summoner -> Arithmetician: up from Summoner's base, then left into Arithmetician's right side (below Time's arrow)
w,h=1612+8-1520,778-592+3   # LineBottomLeft flipped vertically
x,y=place(w,h,0.0,1,-1,(w-8,0),(1612,778))
add('LineSummonerArithmetician','LineBottomLeft','LineOratorMime',1,x,y,w,h,0.0,1,-1)
# 7 Geomancer -> Bard: right from Geomancer's figure above the panels' row, down into Bard's top
x,y,cx,tipy=850,618,1456,670
add('LineGeomancerBard','LineRightBottom','LineArcherNinja',4,x,y,cx+3-x,tipy-20-y)
# 8 Orator -> Dancer: straight left from under Orator's base into Dancer's right side
add('LineOratorDancer','LineLeft','LineTimeArithmetician',1,714,762,1240-714,10)

def cores(a):
    """the 6 px line strips of an arrow in layer units: thin pieces as they are; 16 px strips by the side on the shape's
    edge (the line runs along the outside of an L / U shape, as the arrow heads and the stock Cross pieces show)"""
    W,H=a['w'],a['h']; f=xform(a['x'],a['y'],W,H,a['rot'],a['sx'],a['sy'],0,0); out=[]
    for x0,y0,x1,y1,pn in shape_rects(a['ref'],W,H):
        w,h=x1-x0,y1-y0
        if pn in('Image05','Image17'): continue
        if min(w,h)==6: r=(x0,y0,x1,y1)
        elif h==16 and w>16: r=(x0,y0,x1,y0+6) if y0 <= H-y1 else (x0,y1-6,x1,y1)
        elif w==16 and h>16: r=(x0,y0,x0+6,y1) if x0 <= W-x1 else (x1-6,y0,x1,y1)
        else: continue
        p=[f(r[0],r[1]),f(r[2],r[3])]
        X0,X1=sorted([p[0][0],p[1][0]]); Y0,Y1=sorted([p[0][1],p[1][1]])
        out.append((round(X0),round(Y0),round(X1),round(Y1)))
    return out
def crossings(hide):
    """Bridges as the stock layout makes them: the stock "Cross" piece (a 6 x 14 dark box) drawn over the line beneath,
    across the line on top, so the lower line breaks either side of it. The arrow layer draws its list from the last
    piece in the file to the first, and a copy is put in right after its model (later copies nearer the model), so the
    line drawn first is the lower one. A lower line running across is bridged by the Cross turned a quarter.
    Returns (lower arrow, upper arrow, x, y, turned): the Cross's place in layer units."""
    order=list(reversed(arrows))
    for n in NEW:
        m=[i for i,a in enumerate(order) if a['name']==n['model']][0]
        order.insert(m+1, dict(n,t=10))
    order=[a for a in order if a['name'] not in hide and a['ref']!='Cross']
    newnames={n['name'] for n in NEW}; res=[]
    for i,E in enumerate(order):
        for L in order[i+1:]:
            if E['name'] not in newnames and L['name'] not in newnames: continue   # stock ones have their own
            for e in cores(E):
                for l in cores(L):
                    ev=(e[3]-e[1])>(e[2]-e[0]); lv=(l[3]-l[1])>(l[2]-l[0])
                    if ev==lv: continue
                    if ev:
                        cx=(e[0]+e[2])/2; cy=(l[1]+l[3])/2
                        if e[1]+8<cy<e[3]-8 and l[0]+3<cx<l[2]-3: res.append((E['name'],L['name'],round(cx-3),round(cy-7),False))
                    else:
                        cx=(l[0]+l[2])/2; cy=(e[1]+e[3])/2
                        if l[1]+8<cy<l[3]-8 and e[0]+3<cx<e[2]-3: res.append((E['name'],L['name'],round(cx-3),round(cy-7),True))
    return res
if __name__ == '__main__':
    draw([dict(a, t=10) for a in NEW], sys.argv[1], hide=('LineDragoonSamurai', 'LineSummonerBard', 'LineDragoonDancer'))
    for a in NEW:
        print(f'("{a["name"]}", "{a["model"]}", {a["x"]}, {a["y"]}, {a["w"]}, {a["h"]}, '
              f'{"Quarter" if a["rot"] else "0f"}, {float(a["sx"]):.0f}f, {float(a["sy"]):.0f}f)   // code {a["code"]}')
    print()
    for lo,up,x,y,t in crossings(('LineDragoonSamurai', 'LineSummonerBard', 'LineDragoonDancer')):
        print(f'(Name("{lo}"), {x}, {y}, {"true" if t else "false"}),   // under {up}')
