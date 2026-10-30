"""lootmodel.py - the loot roll of the creation (0x80032A40 -> 0x80032968) READ FROM THE BINARY (table bytes at 0x8002 8E0C + (code & 0x7F) * 16 + index), and its check against the oracle.
[FAIT] disassembly in ../out/dis_80032968_roll_function.txt and ../out/dis_80032A40_creation_roll.txt:
   roll(code): while code < 0x100 and (code & 0x80): s <- s * 0x7D2B89DD + 0xE06A02E7 (the generator word at 0x80098708); index = (s * 16) >> 32 = s >> 28; code <- byte[0x80028E0C + (code & 0x7F) * 16 + index]
               result = code if code < 0x62 else 0.
   creation (0x80032A40): content code = the byte +0x12 of the map placement record when the record exists and the byte is non-zero, else the byte +0x1F of the sprite header (the Beannoid: 252 = 0xFC);
               the rolled item is stored at the entity +0x3C (the placement flag at +0x40).  The death (DestroyEntity 0x8003A59C -> SpawnContents 0x80032B90) reads +0x3C only: no draw.
usage: python -B lootmodel.py [table | check]"""
import sys
import os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'h3critic', 'run'))
import exelib

M32 = 0xFFFFFFFF
BASE = 0x80030000 - 0x71F4


def step(s):
    return (s * 0x7D2B89DD + 0xE06A02E7) & M32


def row(code):
    a = BASE + (code & 0x7F) * 16
    return [exelib.u8(a + i) for i in range(16)]


def roll(code, s):
    """-> (item, new state, number of draws)"""
    n = 0
    while code < 0x100 and (code & 0x80):
        s = step(s)
        n += 1
        code = exelib.u8(BASE + (code & 0x7F) * 16 + (s >> 28))
    return (code if code < 0x62 else 0), s, n


def table(code=0xFC):
    print('level 1: header content code %#x -> row %#x at %#x : %s' % (code, code & 0x7F, BASE + (code & 0x7F) * 16, ['%#x' % b for b in row(code)]))
    dist = {}
    for i, b in enumerate(row(code)):
        if b & 0x80:
            r2 = row(b)
            print('  index %2d -> %#x (again) -> row %#x at %#x : %s' % (i, b, b & 0x7F, BASE + (b & 0x7F) * 16, ['%#x' % x for x in r2]))
            for x in r2:
                dist[x] = dist.get(x, 0) + 1
                if x & 0x80:
                    print('    NESTED third level %#x' % x)
        else:
            print('  index %2d -> %#x (final)' % (i, b))
            dist[b] = dist.get(b, 0) + 16
    tot = sum(dist.values())
    print('distribution over 256 equally likely pairs of draws (level-1 index, level-2 index; a level-1 final code counts 16):')
    for k in sorted(dist):
        print('  code %#04x -> item %#04x, sprite type item+0x1E = %3d : %d/256' % (k, k if k < 0x62 else 0, (k + 0x1E) if 0 < k < 0x62 else 0, dist[k]))
    return dist


if __name__ == '__main__':
    mode = sys.argv[1] if len(sys.argv) > 1 else 'table'
    if mode == 'table':
        table(0xFC)
        print()
        for s in (0x12345678, 0x12345679, 0xDEADBEEF, 0x0BADF00D, 0x27182818):
            item, s2, n = roll(0xFC, s)
            print('creation roll of the Beannoid from the word %08X: %d draws, new word %08X, item %#x (sprite type %d)' % (s, n, s2, item, item + 0x1E if item else 0))
