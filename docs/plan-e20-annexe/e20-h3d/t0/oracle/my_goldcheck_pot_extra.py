"""my_goldcheck_pot.py - replay goldens_pot_extra.json through MY model of A20 and C74 (the model of the critic's my_diff_pot.py, copied here) from an EMPTY memory: any read of an unlisted word is an error.
usage: python -I L.py critic_run my_goldcheck_pot.py"""
import json, os
from machine import M32, s32

H = 0x80127D30
RNG = 0x80098708
EFFSLOT = 0x801E8000
g = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'out', 'goldens_pot_extra.json')))


class StrictMem:
    def __init__(self, reads):
        self.r = {int(k, 16): v for k, v in reads.items()}
        self.ov = {}
        self.miss = set()

    def _w(self, a):
        if a in self.ov:
            return self.ov[a]
        if a in self.r:
            return self.r[a]
        self.miss.add(a)
        return 0

    def rw(self, a):
        a &= M32
        assert a & 3 == 0
        return self._w(a)

    def rws(self, a):
        return s32(self.rw(a))

    def ww(self, a, v):
        self.ov[a & M32] = v & M32


def lcg(s):
    return (s * 0x7D2B89DD + 0xE06A02E7) & M32


def A20(M, J, eff_ret, E):
    M.ww(E + 0x274, M.rw(E + 0x11C))


def C74(M, J, eff_ret, E):
    anim = M.rws(E + 0x88)
    if (anim - 1) & M32 >= 5:
        return
    if anim == 1:
        if (M.rw(E + 0x1C) & 3) != 0:
            return
        J.append(('effect', (0, 14, 0, M.rw(E + 0x114), M.rw(E + 0x118), M.rw(E + 0x11C))))
        if eff_ret:
            for i in range(0, 0x300, 4):
                M.ww(EFFSLOT + i, 0)
        if eff_ret == 0:
            return
        s1 = lcg(M.rw(RNG)); s2 = lcg(s1)
        M.ww(RNG, s2)
        M.ww(eff_ret + 0x5C, 0x20000)
        M.ww(eff_ret + 0x54, (((s1 * 0x30001) >> 32) + 0xFFFE8000) & M32)
        M.ww(eff_ret + 0x58, (((s2 * 0x20001) >> 32) + 0xFFFF0000) & M32)
    elif anim == 2:
        M.ww(E + 0xB8, (s32((M.rw(E + 0x274) - M.rw(E + 0x11C)) & M32) >> 1) & M32)
        sup = M.rw(H + 0x12C)
        if sup != E:
            return
        M.ww(E + 0xB8, 0xFFFF8000)
        M.ww(E + 0x88, 3)
    elif anim == 3:
        sup = M.rw(H + 0x12C)
        if sup == E:
            return
        M.ww(E + 0x88, 2)
    elif anim == 4:
        sup = M.rw(H + 0x12C)
        if sup == E:
            return
        if M.rws(H + 0xB8) > 0:
            M.ww(H + 0xB8, 0x98000)
            M.ww(E + 0x88, 5)
        else:
            M.ww(E + 0x88, 2)
    elif anim == 5:
        M.ww(E + 0xB8, (s32((M.rw(E + 0x274) - M.rw(E + 0x11C)) & M32) >> 1) & M32)


bad = 0
miss = 0
byfn = {}
for n, v in enumerate(g['vectors']):
    fn = v['fn']
    M = StrictMem(v['reads'])
    J = []
    E = int(v['self'], 16)
    eff_ret = int(v['eff_ret'], 16)
    {'A20': A20, 'C74': C74}[fn](M, J, eff_ret, E)
    wr = {int(k, 16): w for k, w in v['writes'].items()}
    # the words the golden lists as written must be written by the model with the same value; a model write that is not in the golden must equal the value it read (a write of the same value)
    ok = all(a in M.ov and M.ov[a] == w for a, w in wr.items()) and all((a in wr) or (M.r.get(a) == w) or (a not in M.r) for a, w in M.ov.items())
    jr = [tuple(x) for x in v['journal']]
    jm = [(k, tuple(a)) for k, a in J]
    gj = [(j[0], tuple(j[1:])) for j in jr]
    ok = ok and gj == jm
    byfn.setdefault(fn, [0, 0])
    byfn[fn][0] += 1
    if not ok:
        bad += 1
        byfn[fn][1] += 1
        if bad < 4:
            print('DIFF', fn, n, {hex(a): hex(w) for a, w in wr.items()}, {hex(a): hex(w) for a, w in M.ov.items()}, gj, jm)
    if M.miss and miss < 6:
        print('UNLISTED READ', fn, n, [hex(a) for a in sorted(M.miss)], 'self', hex(E), 'anim', hex(M.r.get(E + 0x88, -1)))
    miss += len(M.miss)
print('vectors', len(g['vectors']), 'differences', bad, 'reads of unlisted words:', miss, byfn)
