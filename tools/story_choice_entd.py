"""P5 story choices, Araguay Woods (battle 404): the hard answer's extra units live in the game's own battle entries
(Regabond 2027-01-02). Entries copied in at battle load never got a unit record (the 2027-01-02 Dorter probe), so the
two Goblins and the Red Panther are written into the shipped battle_entd4_ent.bin, entries 9-11 of battle 404, as
copies of Goblin entry 3 (level 8, enemy team) with their own job, tile and unit id. StoryChoices.cs builds them hidden
at load and brings them in on the first turn when the hard answer was picked.
Idempotent. Usage: python -I -X utf8 tools/story_choice_entd.py"""
import os
REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = os.path.join(REPO, 'FFT.Regabonds.Rebalance', 'FFTIVC', 'data', 'enhanced', 'fftpack', 'battle_entd4_ent.bin')
BATTLE, FIRST, SIZE = 404, 384, 40
ADD = [(9, 97, 9, 4, 0x87), (10, 97, 10, 4, 0x88), (11, 103, 9, 7, 0x89)]   # entry, job (97 Goblin, 103 Red Panther), x, y, unit id
b = bytearray(open(P, 'rb').read())
o = (BATTLE - FIRST) * 16 * SIZE
src = b[o + 3 * SIZE:o + 4 * SIZE]
assert src[0x0A] == 97 and src[0x20] == 0x83, 'entry 3 is not the Goblin'
for slot, job, x, y, uid in ADD:
    d = o + slot * SIZE
    assert b[d] == 0 or b[d + 0x20] == uid, f'entry {slot} is in use'
    e = bytearray(src); e[0x0A] = job; e[0x19] = x; e[0x1A] = y; e[0x1B] = 3; e[0x20] = uid
    b[d:d + SIZE] = e
open(P, 'wb').write(b)
print('battle 404 entries 9-11:', ', '.join(f'{j} at ({x},{y})' for _, j, x, y, _ in ADD))
