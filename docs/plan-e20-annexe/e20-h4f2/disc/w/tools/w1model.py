"""w1model.py - h4f1 discovery (read-only): MY OWN Python models of the water-1 functions, written from my reading of the capstone listings of ALUN_CD.EXE (France) (e20-h4/work/lst/drv_80035790.txt, C75_8007bd8c.txt,
heal_water_80032F84.txt, cancel_80034C54.txt, cancel_800350C0.txt), NOT from the e20-h4 models:
  driver  0x80035790 (phases 0, 1, 2 ; items 0x2D and 0x2E ; slope guard 0x800351B8 ; general cancel 0x800350C0 restricted to the items 0 / 0x2D / 0x2E / the neutral 0x2B)
  heal    0x80032F84 (the water-1 heal)
  cancel  0x80034C54 (water 1 and 2)
  C75     0x8007BD8C (the orb)
The query 0x8003AF70 + sort 0x8003AE04 (hoare, query) and destroy_nofx are the h4d2 model (tools/f1model.py, imported: my copy of the h4b brick re-written by the h4d2 discovery).
The models read the machine state through S (a state view with g(addr) / p(addr, v) over 32-bit words, b(addr) bytes, journal list S.j) and are compared by the generators with the REAL MIPS code run by the harness.
`mode` arguments select the reproduce / correct variants of the query defects (INFERENCE): corrected = inclusive bound, sort from 2 results."""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import f1model as F1
from f1model import M, s32, ent, lcg, draw, hoare, query, destroy_nofx, HERO, ENT0, STRIDE, INUSE, PHASE, COUNTER, RNG, COUNT, PTRS, KEYS
import exelib as E

HEAL = 0x80127118                 # the heal counter of the pilot (phase 1)
PADHOLD = 0x80126F28              # halfword: the pad hold word
TAB_EAU1, TAB_EAU2 = 0x80023544, 0x8002357C
SIN, COS = 0x800204F0, 0x800206F0
DIRX, DIRY = 0x80023654, 0x80023694


def u16(a):
    return E.DATA[E.off(a)] | (E.DATA[E.off(a) + 1] << 8)


def sin_tab(i):
    return E.s16(SIN + 2 * (i & 255))


def cos_tab(i):
    return E.s16(COS + 2 * (i & 255))


def mul_lo(a, b):
    """lo word of a signed 32 x 32 multiplication (mult / mflo)"""
    return (s32(a) * s32(b)) & M


def hi_unsigned(a, b):
    return ((a & M) * (b & M)) >> 32


def guard(S):                      # 0x800351B8
    slope = S.g(HERO + 0x18C)
    anim = S.g(HERO + 0x88)
    if slope == 4 or ((anim - 0x32) & M) >= 2:
        cancel_general(S)
        return 1
    return 0


def cancel_general(S):             # 0x800350C0 restricted to the items the water generators use
    it = S.g(INUSE)
    if it == 0:
        return
    idx = (it - 0x1F) & M
    if idx < 0x14 and it in (0x2D, 0x2E):
        cancel_water(S)
    elif idx < 0x14 and it != 0x2B:
        raise NotImplementedError('item %#x cancel is another function' % it)
    S.p(INUSE, 0)


def cancel_water(S):               # 0x80034C54
    count = s32(S.g(COUNT))
    if count <= 0:
        return
    i = 1
    while True:
        e = ent(i)
        if S.g(e + 0x68) == 0x13 and S.g(e + 0x10) == 2:
            S.j.append(('effect', 0, 0x1A, 0, S.g(e + 0x114), S.g(e + 0x118), S.g(e + 0x11C)))
            S.eff()
            destroy_nofx(S, e)
        i += 1
        if count < i:
            break


def heal_water(S, a0):             # 0x80032F84 : a0 = the entity healed, the effects are made at the HERO (s4 = 0x80127D30)
    hpmax = S.g(a0 + 0x18)
    hp = S.g(a0 + 0x14)
    half = s32((hpmax + (hpmax >> 31)) & M) >> 1                   # srl 31, addu, sra 1  (the quotient toward zero)
    if half < 5:
        half = 5
    new = (hp + half) & M
    if s32(hpmax) < s32(new):
        new = hpmax
    S.p(a0 + 0x14, new)
    for _ in range(4):
        S.j.append(('effect', 0, 14, 0, S.g(HERO + 0x114), S.g(HERO + 0x118), (S.g(HERO + 0x11C) + 0x100000) & M))
        t1 = S.eff()
        if t1:
            r1 = lcg(S.g(RNG))
            r2 = lcg(r1)
            S.p(RNG, r2)
            S.p(t1 + 0x5C, 0x20000)
            S.p(t1 + 0x54, (hi_unsigned(r1, 0x20001) + 0xFFFF0000) & M)
            S.p(t1 + 0x58, (hi_unsigned(r2, 0x30001) + 0xFFFE8000) & M)


def heal_full(S, a0):              # 0x80033274 (h4f2: the item 0x2E heals with it ; the shared pilot needs it): Hp = HpMax, eight rings of the global effect 14 at the hero (Z + 0x80000)
    S.p(a0 + 0x14, S.g(a0 + 0x18))
    for k in range(8):
        S.j.append(('effect', 0, 14, 0, S.g(HERO + 0x114), S.g(HERO + 0x118), (S.g(HERO + 0x11C) + 0x80000) & M))
        a = S.eff()
        if a:
            xk, yk = E.s16(DIRX + 8 * k), E.s16(DIRY + 8 * k)
            S.p(a + 0x3C, (S.g(a + 0x3C) + (xk << 11)) & M)
            S.p(a + 0x40, (S.g(a + 0x40) + (yk << 11)) & M)
            idx = (8 + 4 * k) & 31
            S.p(a + 0x5C, 0x30000)
            S.p(a + 0x54, (E.s16(DIRX + 2 * idx) * 448) & M)
            S.p(a + 0x58, (E.s16(DIRY + 2 * idx) * 448) & M)


def driver(S, item, spawn_ret):    # 0x80035790 ; spawn_ret(type) -> pointer or 0 (the stub of 0x80039F58)
    ph = s32(S.g(PHASE))
    if ph == 1:
        return _phase1(S, item)
    if ph == 0:
        if guard(S):
            return 1
        tbl = TAB_EAU1 if item == 0x2D else TAB_EAU2
        k = 0
        tick = u16(tbl)
        if not (s32(S.g(COUNTER)) < tick):
            while True:
                if tick == S.g(COUNTER):
                    _spawn_orb(S, tbl + 14 * k, spawn_ret)
                k += 1
                tick = u16(tbl + 14 * k)
                if s32(S.g(COUNTER)) < tick:
                    break
        if tick != 0xFFFF:
            return 0
        S.p(HEAL, 0)
        S.p(PHASE, (S.g(PHASE) + 1) & M)
        return 0
    if ph == 2:
        return _phase2(S)
    return 0


def _spawn_orb(S, rec, spawn_ret):
    p0, p1, p2, p3, base, dur = (E.s16(rec + 2), E.s16(rec + 4), E.s16(rec + 6), E.s16(rec + 8), E.s16(rec + 10), E.s16(rec + 12))
    q = spawn_ret(0x13)
    S.j.append(('spawn', HERO, 0, 0x13, S.g(HERO + 0x114), S.g(HERO + 0x118), (S.g(HERO + 0x11C) + 0x80000) & M, 0))
    if q == 0:
        return
    counter = S.g(COUNTER)
    S.p(q + 0x70, 0xFE)
    S.p(q + 0x274, p0 & M)
    S.p(q + 0x278, p1 & M)
    S.p(q + 0x27C, p2 & M)
    S.p(q + 0x288, 0)
    S.p(q + 0x280, p3 & M)
    S.p(q + 0x284, 1)
    v = s32(base + s32(mul_lo(p3, counter)))
    # a remainder at the C: the quotient is taken toward zero
    adj = v if v >= 0 else v + 255
    S.p(q + 0x28C, (v - ((adj >> 8) << 8)) & M)
    S.p(q + 0x290, (dur - s32(counter)) & M)


def _phase1(S, item):
    if guard(S):
        return 1
    h = (S.g(HEAL) + 1) & M
    S.p(HEAL, h)
    if h == 30:
        if item == 0x2D:
            heal_water(S, HERO)
            S.j.append(('sound', 0x31))
        else:
            heal_full(S, HERO)
            S.j.append(('sound', 0x30))
    if s32(S.g(HEAL)) < 0x3C:
        return 0
    S.p(HERO + 0x88, 0x34)
    S.p(PHASE, (S.g(PHASE) + 1) & M)
    return 0


def _phase2(S):
    if S.g(HERO + 0x88) == 0x34:
        return 0
    count = s32(S.g(COUNT))
    if count <= 0:
        return 1
    i = 1
    while True:
        e = ent(i)
        if S.g(e + 0x68) == 0x13 and s32(S.g(e + 0x290)) > 0:
            return 0
        i += 1
        if count < i:
            break
    return 1


def c75(S, e, dirto, mode='binary'):
    """the orb 0x8007BD8C.  dirto(dx, dy) -> the direction 0..31 of the REAL 0x8002E814 in the generators."""
    hold = S.b(PADHOLD) | (S.b(PADHOLD + 1) << 8)                 # lhu: a halfword
    if hold & 0x20 == 0:
        S.p(e + 0x290, (S.g(e + 0x290) - 1) & M)
    dur = s32(S.g(e + 0x290))
    base = e + 0x274
    if dur > 0:
        md = S.g(e + 0x284)
        r = s32(S.g(e + 0x288))
        p0 = s32(S.g(e + 0x274))
        p2 = S.g(e + 0x27C)
        tgt = s32(S.g((base + ((md << 2) & M)) & M))
        if tgt < r:
            r = s32((r - p2) & M)
            still = tgt < r
        else:
            r = s32((r + p2 + ((1 if r < p0 else 0) << 6)) & M)
            still = r < tgt
        if not still:
            r = tgt
            S.p(e + 0x284, (md ^ 1) & M)
        S.p(e + 0x288, r & M)
        ang = (S.g(e + 0x28C) + S.g(e + 0x280)) & 0xFF
        S.p(e + 0x28C, ang)
        s_r = mul_lo(sin_tab(ang), r)
        c_r = mul_lo(cos_tab(ang), r)
        px = (S.g(HERO + 0x114) + ((s_r << 1) + s_r) + S.g(HERO + 0xC4) - S.g(e + 0x114)) & M
        S.p(e + 0xCC, px)
        py = (S.g(HERO + 0x118) + ((c_r << 1) & M) + S.g(HERO + 0xC8) - S.g(e + 0x118)) & M
        S.p(e + 0xD0, py)
        S.p(e + 0xB8, ((S.g(HERO + 0x11C) - S.g(e + 0x11C)) + 0x80000) & M)
        return
    if dur == 0:
        atk = S.g(e + 0x1C8)
        attr = S.b(atk) & 0xF
        keys, ptrs = query(S, e, 1, attr, mode)
        n = len(keys)
        S.query_calls.append(n)
        for k in range(n):
            S.p(PTRS + 4 * k, ptrs[k])
            S.p(KEYS + 4 * k, keys[k])
        aimed = None
        if n:
            if s32(S.g(KEYS)) < 0x3840:
                tp = S.g(PTRS)
                aimed = dirto((S.g(tp + 0x114) - S.g(e + 0x114)) & M, (S.g(tp + 0x118) - S.g(e + 0x118)) & M)
        d = aimed if aimed is not None else draw(S, 0x20)
        S.p(e + 0x274, (E.s16(DIRX + 2 * d) << 8) & M)
        S.p(e + 0x6C, (S.g(e + 0x6C) | 0x2130) & M)
        S.p(e + 0xB8, 0xA0000)
        S.p(e + 0x278, (E.s16(DIRY + 2 * d) << 8) & M)
    S.p(e + 0xCC, S.g(e + 0x274))
    S.p(e + 0xD0, S.g(e + 0x278))
