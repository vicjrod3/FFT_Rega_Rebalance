import sys;sys.path.insert(0,'.')
from lib import *
from capstone import CS_OP_MEM
import capstone
md.detail=True
X86_REG_RIP=capstone.x86.X86_REG_RIP
def sig(a,n):
    out=[]
    for ins in md.disasm(bytes(img[a:a+n+16]),a):
        if ins.address>=a+n: break
        b=list(ins.bytes); mask=[True]*len(b)
        if ins.mnemonic in ('call','jmp') and b[0] in (0xe8,0xe9): mask[1:]=[False]*4
        elif ins.mnemonic.startswith('j') and len(b)>=5 and b[0] in (0x0f,0xe9): mask[-4:]=[False]*4
        for op in ins.operands:
            if op.type==CS_OP_MEM and op.mem.base==X86_REG_RIP:
                off=ins.disp_offset; mask[off:off+4]=[False]*4
        out+= [f'{x:02X}' if m else '??' for x,m in zip(b,mask)]
    return ' '.join(out)
def count(s):
    pat=[None if t=='??' else int(t,16) for t in s.split()]
    t=bytes(img[TS:TE]); first=pat[0]; hits=[]
    i=t.find(bytes([first]))
    while i>=0:
        if all(p is None or t[i+k]==p for k,p in enumerate(pat)): hits.append(hex(TS+i))
        i=t.find(bytes([first]),i+1)
    return hits
for name,a,n in (('gun formula 3',0x3071a4,0x36),('weapon XA',0x305a48,0x30),('item data',0x2b8c44,0x18)):
    s=sig(a,n); print(name,hex(a)); print('  ',s); print('  hits',count(s))
