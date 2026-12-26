exec(open('lib.py').read())
import re
hits=[]
pat=re.compile(r'\[(\w+) \+ \1 (\+|-) (0x4c|0x4d|0xcc|0xcd|0x34|0x33)\]|\[(\w+)\*2 (\+|-) (0x4c|0x4d|0xcc|0xcd|0x34|0x33)\]')
for (b,e) in funcs:
    if b<TS or e>TE: continue
    for i in md.disasm(bytes(img[b:e]),b):
        if i.mnemonic=='lea' and pat.search(i.op_str): hits.append((hex(i.address),i.op_str))
print(len(hits)); [print(h) for h in hits[:60]]
