exec(open('lib.py').read())
import sys,struct
targets=[int(x,16) for x in sys.argv[1:]]
t=bytes(img[TS:TE])
# scan for rip-relative disp32 pointing to target: for each pos, check 4 bytes
for tg in targets:
    res=[]
    for i in range(len(t)-4):
        d=struct.unpack_from('<i',t,i)[0]
        # assume instruction ends at i+4 (no imm)
        if TS+i+4+d==tg: res.append(TS+i)
    print(hex(tg),[hex(r) for r in res[:20]])
