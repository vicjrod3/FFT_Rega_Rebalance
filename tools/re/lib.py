import pefile,struct,bisect
EXE="C:/Program Files (x86)/Steam/steamapps/common/FINAL FANTASY TACTICS - The Ivalice Chronicles/FFT_enhanced.exe"
pe=pefile.PE(EXE,fast_load=True); BASE=pe.OPTIONAL_HEADER.ImageBase
img=pe.get_memory_mapped_image()
text=[s for s in pe.sections if s.Name.startswith(b'.text')][0]
TS,TE=text.VirtualAddress,text.VirtualAddress+text.Misc_VirtualSize
pd=[s for s in pe.sections if s.Name.startswith(b'.pdata')][0]
funcs=[]
for o in range(pd.VirtualAddress,pd.VirtualAddress+pd.Misc_VirtualSize,12):
    b,e,u=struct.unpack_from('<III',img,o)
    if b: funcs.append((b,e))
funcs.sort(); starts=[f[0] for f in funcs]
def func_of(rva):
    i=bisect.bisect_right(starts,rva)-1
    return funcs[i] if i>=0 and funcs[i][0]<=rva<funcs[i][1] else None
def callers(target):
    out=[]; t=img[TS:TE]; i=0
    while True:
        i=t.find(b'\xe8',i)
        if i<0: break
        rel=struct.unpack_from('<i',t,i+1)[0]
        if TS+i+5+rel==target: out.append(TS+i)
        i+=1
    return out
from capstone import Cs,CS_ARCH_X86,CS_MODE_64
md=Cs(CS_ARCH_X86,CS_MODE_64)
def dis(rva,n=4000):
    for ins in md.disasm(bytes(img[rva:rva+n]),rva): yield ins
import re as _re
def show(a, maxn=0x400, stop_ret=True):
    f=func_of(a); end=f[1] if f else a+maxn
    for ins in dis(a, end-a):
        s=ins.op_str
        m=_re.search(r'rip \+ (0x[0-9a-f]+)',s)
        if m: s+=f'   ; [{hex(ins.address+ins.size+int(m.group(1),16))}]'
        print(hex(ins.address),ins.mnemonic,s)
