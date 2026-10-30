"""model_rock.py - h3e reading: the geometric model of 'the bomb opens the rock' (vec95.model for 0x95 + the box schedule of the bomb's animation 1), compared with the keys of k_rock95.py (grid and axes, maps 10 and 14).
Box schedule read from the key of the centre (stored box at the end of the tick k, 'frame_box' on): k+17..19: 16x8x11 at (cx-8, cy-4); k+20..23: 28x20x19 at (cx-14, cy-10); k+24..25: 44x28x27 at (cx-23, cy-14);
k+26..31: 48x32x31 at (cx-24, cy-16); none from k+32 (the frame box is off, the stored box stays).  The model asks 0x95 (mask 0x0808, nibble 4) at the end of each tick: Result 1 = what the program of the next tick sees.
usage: python -B model_rock.py KEYFILE MAP"""
import re
import sys
from vec95 import model, OPERANDS_FOR
SCHED = [(17, 19, 16, 8, 11, -8, -4), (20, 23, 28, 20, 19, -14, -10), (24, 25, 44, 28, 27, -23, -14), (26, 31, 48, 32, 31, -24, -16)]


def predict(mapid, cx, cy, bz):
    op = OPERANDS_FOR[mapid]
    ones = []
    for (a, b, w, d, h, ox, oy) in SCHED:
        for k in range(a, b + 1):
            ent = dict(st=3, blk=0, fl=0x13234E, box=1, atk=1, attr=4, hx=((cx + ox) << 16), hy=((cy + oy) << 16), hz=(bz << 16) + 1, w=(w << 16) - 1, d=(d << 16) - 1, h=(h << 16) - 1)
            if model(op, [ent]):
                ones.append(k)
    return (ones[0] if ones else None), ones


def main():
    keyfile, mapid = sys.argv[1], int(sys.argv[2])
    op = OPERANDS_FOR[mapid]
    rx, ry, rz = op[1] * 24, op[2] * 16, op[3] * 16
    cx0, cy0 = rx + (op[4] * 24) // 2, ry + (op[5] * 16) // 2
    txt = open(keyfile).read().split('\n')
    n = bad = 0
    sec = None
    grid_dys = []
    for l in txt:
        m = re.match(r'dy\s+([+-]\d+) \|(.*)', l)
        if m:
            dy = int(m.group(1))
            cells = m.group(2).split()
            for i, c in enumerate(cells):
                dx = -96 + 16 * i
                f, cnt = c.split('/')
                first = None if f == '.' else int(f)
                p_first, p_ones = predict(mapid, cx0 + dx, cy0 + dy, rz)
                n += 1
                if (p_first, len(p_ones)) != (first, int(cnt)):
                    bad += 1
                    print('GRID MISMATCH dx %d dy %d key (%s,%s) model (%s,%d)' % (dx, dy, first, cnt, p_first, len(p_ones)))
        if l.startswith('X axis'):
            sec = 'x'
        elif l.startswith('Y axis'):
            sec = 'y'
        m = re.match(r'\s+d([xy])\s+([+-]\d+) -> (\S+) / (\d+)', l)
        if m:
            ax, d, f, cnt = m.group(1), int(m.group(2)), m.group(3), int(m.group(4))
            first = None if f == '.' else int(f)
            p_first, p_ones = predict(mapid, cx0 + (d if ax == 'x' else 0), cy0 + (d if ax == 'y' else 0), rz)
            n += 1
            if (p_first, len(p_ones)) != (first, cnt):
                bad += 1
                print('AXIS MISMATCH d%s %d key (%s,%s) model (%s,%d)' % (ax, d, first, cnt, p_first, len(p_ones)))
    print('%s: %d points compared, %d mismatches' % (keyfile.split('/')[-1], n, bad))


if __name__ == '__main__':
    main()
