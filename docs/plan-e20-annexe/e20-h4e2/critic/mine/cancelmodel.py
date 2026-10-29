import struct, json
import mdis as m
from kv import load
M = 0xFFFFFFFF
A, Cc = 0x7D2B89DD, 0xE06A02E7
def s16(a): return struct.unpack_from('<h', m.D, m.off(a))[0]
TABX = [s16(0x80023654 + 2*i) for i in range(32)]
TABY = [s16(0x80023694 + 2*i) for i in range(32)]
def step(s): return (s * A + Cc) & M
def hi(a, b): return ((a & M) * (b & M)) >> 32
def cancel_model(rng, entities, count, reservoir_full=lambda n: False):
    """entities: list of (slot, type, status, x, y, z). returns (events, new rng, draws, statuses)"""
    ev = []; draws = 0; n_created = 0
    out_status = {}
    for slot in range(1, count + 1):
        e = [x for x in entities if x[0] == slot]
        if not e: continue
        _, typ, st, x, y, z = e[0]
        if typ != 0x18 or st != 2: continue
        out_status[slot] = 3
        for i in range(16):
            s1 = step(rng); s2 = step(s1); rng = s2; draws += 2
            r1 = hi(s1, 0x20); r2 = hi(s2, 0x600001)
            created = not reservoir_full(n_created)
            if created:
                n_created += 1
                s3 = step(rng); rng = s3; draws += 1
                r3 = hi(s3, 0x10001)
                ev.append((x, y, z + r2, TABX[r1] << 9, TABY[r1] << 9, r3 - 0x8000))
            else:
                ev.append((x, y, z + r2, None, None, None))
    return ev, rng, draws, out_status
if __name__ == '__main__':
    k = load('wind2_hurt100_pf'); rows = {r['t']: r for r in k['rows']}
    r = rows[100]
    ev, rng, draws, st = cancel_model(r['rng0'], [(1, 24, 2, 6553600, 6553600, 1)], 1)
    print("draws", draws, "final rng", rng, "(key rng2:", r['rng2'], ", rng1:", r['rng1'], ")")
    mine = [(e[0], e[1], e[2]) for e in ev]
    keyfx = []
    import re
    for s in r['events']:
        mm = re.match(r'fx\(id=18,a2=0,x=(-?\d+),y=(-?\d+),z=(-?\d+)\)', s)
        if mm: keyfx.append(tuple(int(g) for g in mm.groups()))
    print("events equal:", mine == keyfx, len(mine), len(keyfx))
    mf = [[e[3], e[4], e[5]] for e in ev]
    print("forces equal:", mf == r['fxforce'])
    print(ev[0])
