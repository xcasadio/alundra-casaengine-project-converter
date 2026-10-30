"""Critic's own model of the shared pilot 0x80035790 for the item 0x2E (water tome 2), written from MY disassembly (cx.py) of
0x80035790 / 0x800351B8 / 0x80033274, replayed on the discoverer's driver vectors (full: returns, final stores, journal).
Guard-cancel vectors (the guard calls the general cancel 0x800350C0 -> 0x80034C54, same code as 0x2D, confirmed by h4f1) are counted and skipped.
usage: python -B m2_driver.py VECTORS.json [MUTANT_NAME]"""
import json, sys
import cx
from cx import u16, s16

M = 0xFFFFFFFF
HERO = 0x80127D30
FX_PTR = 2149482496  # the effect slot returned by the effect stub (writes at +0x3c = 2149482556)


def s32(x):
    x &= M
    return x - (1 << 32) if x & 0x80000000 else x


class Mem:
    def __init__(s, reads):
        s.b = {}
        s.w = {}
        s.stores = {}
        for a, sz, v in reads:
            for i in range(sz):
                s.b[a + i] = (v >> (8 * i)) & 0xFF

    def r(s, a, sz=4):
        v = 0
        for i in range(sz):
            if a + i in s.w:
                x = s.w[a + i]
            elif a + i in s.b:
                x = s.b[a + i]
            else:
                raise KeyError(hex(a + i))
            v |= x << (8 * i)
        return v

    def rs(s, a):
        return s32(s.r(a, 4))

    def wr(s, a, sz, v):
        v &= (1 << (8 * sz)) - 1
        for i in range(sz):
            s.w[a + i] = (v >> (8 * i)) & 0xFF
        s.stores[(a, sz)] = v


TAB_X = 0x80023654
TAB_Y = 0x80023694
TABLE = {0x2D: 0x80023544}   # any other item -> 0x8002357C


def destroy_nofx(m, e):
    m.wr(e + 0x10, 4, 4)
    m.wr(e + 0x228, 4, 0xFFFFFFFF)
    fx = m.r(e + 0x1B8)
    if fx:
        m.wr(fx + 0x68, 4, 0)
        m.wr(e + 0x1B8, 4, 0)
    plat = m.r(e + 0x28)
    if plat:
        m.wr(plat + 0x2C, 4, 0)


def water_cancel(m, jr, mut=None):   # 0x80034C54, the argument is not read
    cnt = m.rs(0x80134360)
    if cnt <= 0:
        return
    top = cnt if mut != 'excl' else cnt - 1
    for i in range(1, top + 1):
        e = HERO + 0x294 * i
        if m.rs(e + 0x68) == 19 and (mut == 'cancel_anystatus' or m.rs(e + 0x10) == 2):
            jr.append((0, 'effect_3BDD8', [0, 26, 0, m.rs(e + 0x114) & M, m.rs(e + 0x118) & M, m.rs(e + 0x11C) & M]))
            destroy_nofx(m, e)


def general_cancel(m, jr, mut=None):  # 0x800350C0
    item = m.rs(0x80127164)
    if item == 0:
        return
    idx = item - 0x1F
    if 0 <= idx < 0x14 and u32tab(0x800233EC + 4 * idx) == 0x80035148:
        water_cancel(m, jr, mut)
    m.wr(0x80127164, 4, 0)


def u32tab(a):
    return cx.u32(a)


def run(v, mut=None):
    item = v['args'][0]
    c = v['case']
    m = Mem(v['reads'])
    jr = []
    ph = m.rs(0x80127160)
    spawn_ptr = v['stub_spawn_ret'].get('19', 0) if c['spawn'] else 0
    mask = c['mask']

    def guard():   # 0x800351B8: True = it cancelled (returns 1)
        slope = m.rs(HERO + 0x18C)
        anim = m.rs(HERO + 0x88)
        if slope == 4 and mut != 'noslope':
            return True
        return not (0 <= anim - 50 < (3 if mut == 'anim3' else 2))

    def gcancel():
        general_cancel(m, jr, mut)

    if ph == 0:
        if guard():
            gcancel()
            return 1, m, jr, None
        base = 0x80023544 if item == 0x2D else 0x8002357C
        if mut == 'table_all2e': base = 0x8002357C
        if mut == 'tab_swap':
            base = 0x8002357C if item == 0x2D else 0x80023544
        s1 = base
        cnt = m.rs(0x8012715C)
        tick = u16(s1)
        if cnt < tick:
            pass
        else:
            while True:
                if m.rs(0x8012715C) == tick:
                    hx = m.rs(HERO + 0x114); hy = m.rs(HERO + 0x118); hz = m.rs(HERO + 0x11C)
                    jr.append((0, 'spawn_39F58', [HERO, 0, 19, hx & M, hy & M, (hz + (0x80000 if mut != 'z0' else 0)) & M, 0]))
                    if spawn_ptr:
                        p0, p1, p2, p3, bs, du = [s16(s1 + 2 + 2 * i) for i in range(6)]
                        a = spawn_ptr
                        m.wr(a + 0x70, 4, 0xFE if mut != 'a70' else 0xFF)
                        m.wr(a + 0x274, 4, p0); m.wr(a + 0x278, 4, p1); m.wr(a + 0x27C, 4, p2)
                        m.wr(a + 0x288, 4, 0)
                        m.wr(a + 0x280, 4, p3 if mut != 'p3zero' else 0)
                        m.wr(a + 0x284, 4, 1 if mut != 'mode0' else 0)
                        t = s32(bs + p3 * cnt)
                        adj = t if t >= 0 else t + 255
                        rem = t - ((adj >> 8) << 8)
                        if mut == 'rem_floor': rem = t % 256
                        if mut == 'rem_nomod': rem = t
                        m.wr(a + 0x28C, 4, rem)
                        m.wr(a + 0x290, 4, du - cnt if mut != 'dur_nocnt' else du)
                s1 += 14
                tick = u16(s1)
                if cnt < tick:
                    break
        if tick != 0xFFFF:
            return 0, m, jr, None
        m.wr(0x80127118, 4, 0)
        m.wr(0x80127160, 4, ph + 1)
        return 0, m, jr, None

    if ph == 1:
        if guard():
            gcancel()
            return 1, m, jr, None
        h = (m.rs(0x80127118) + 1)
        m.wr(0x80127118, 4, h)
        if h == (31 if mut == 'heal31' else 29 if mut == 'heal29' else 30):
            if item == 0x2D:
                return 'heal2d', None, None, None
            # 0x80033274 (a0 = hero, a1 = 0x25 unread)
            hpmax = m.rs(HERO + 0x18)
            m.wr(HERO + 0x14, 4, hpmax if mut != 'heal_half' else min(hpmax, m.rs(HERO + 0x14) + max(5, hpmax // 2)))
            for i in range(7 if mut == 'rings7' else 8):
                jr.append((0, 'effect_3BDD8', [0, 14, 0, m.rs(HERO + 0x114) & M, m.rs(HERO + 0x118) & M, (m.rs(HERO + 0x11C) + 0x80000) & M]))
                if (mask >> i) & 1:
                    a = FX_PTR
                    ox = s16(TAB_X + 2 * (4 * i)); oy = s16(TAB_Y + 2 * (4 * i))
                    m.wr(a + 0x3C, 4, m.rs(a + 0x3C) + (ox << 11))
                    m.wr(a + 0x40, 4, m.rs(a + 0x40) + (oy << 11))
                    idx = ((4 if mut == 'idx4' else 8) + 4 * i) & 31
                    fx = s16(TAB_X + 2 * idx); fy = s16(TAB_Y + 2 * idx)
                    m.wr(a + 0x5C, 4, 0x20000 if mut == 'fz2' else 0x30000)
                    m.wr(a + 0x54, 4, fx * 448)
                    m.wr(a + 0x58, 4, fy * 448)
            snd = 0x30
            if mut == 'snd31':
                snd = 0x31
            jr.append((0, 'sound', snd))
        if m.rs(0x80127118) < (61 if mut == 'end61' else 59 if mut == 'end59' else 60):
            return 0, m, jr, None
        m.wr(HERO + 0x88, 4, 0x34)
        m.wr(0x80127160, 4, ph + 1)
        return 0, m, jr, None

    if ph == 2:
        if m.rs(HERO + 0x88) == 0x34:
            return 0, m, jr, None
        cnt = m.rs(0x80134360)
        if (cnt <= 0 if mut != 'p2cnt0' else cnt < 0):
            return 1, m, jr, None
        for i in range(1, (cnt if mut == 'p2excl' else cnt + 1)):
            e = HERO + 0x294 * i
            if m.rs(e + 0x68) == 0x13 and (m.rs(e + 0x290) >= 0 if mut == 'p2ge' else m.rs(e + 0x290) > 0):
                return 0, m, jr, None
        return 1, m, jr, None
    return 0, m, jr, None


def compare(v, mut=None):
    try:
        r, m, jr, _ = run(v, mut)
    except KeyError as ex:
        return 'unlisted', hex(int(str(ex).strip("'\""), 16)) if False else str(ex)
    if r == 'guard':
        return 'guard', None
    if r == 'heal2d':
        return 'skip2d', None
    exp_w = {(a, sz): val for a, sz, val in v['writes']}
    ok = (r == v['ret']) and (m.stores == exp_w)
    exp_j = [(j[0], j[1], j[2]) for j in v.get('journal', [])]
    ok = ok and [(a, b, list(c) if isinstance(c, list) else c) for a, b, c in jr] == [(a, b, c) for a, b, c in exp_j]
    return ('ok' if ok else 'bad'), (r, m.stores, exp_w, jr, exp_j) if not ok else None


if __name__ == '__main__':
    d = json.load(open(sys.argv[1]))
    mut = sys.argv[2] if len(sys.argv) > 2 else None
    import collections
    cnt = collections.Counter()
    shown = 0
    for v in d['vectors']:
        st, info = compare(v, mut)
        cnt[st] += 1
        if st in ('bad', 'unlisted') and shown < 4:
            shown += 1
            print(st, v['id'], v['case'], str(info)[:900])
    print(sys.argv[1].split('/')[-1], 'mut=', mut, dict(cnt))
