"""w2model.py - h4f2 discovery (read-only): MY OWN Python model of the water-2 side of the shared pilot of ALUN_CD.EXE (France), written from my reading of the capstone listings
(e20-h4/work/lst/drv_80035790.txt, heal_full_80033274.txt, cancel_80034C54.txt, cancel_800350C0.txt, f_8003A774_DestroyNoFx.txt, and the guard 0x800351B8 of the h4 annex), NOT from w1model.py / f1model.py
(it imports neither: only exelib for the tables of the executable).
  driver  0x80035790   items 0x2D and 0x2E, phases 0, 1, 2 ; guard 0x800351B8 ; general cancel 0x800350C0 (table 0x800233EC of the h4 listing, restricted to the targets that exist for the items in use of the vectors)
  heal    0x80033274   the full heal of the water 2 (Hp = HpMax, eight rings of the global effect 14)
  cancel  0x80034C54   the cancel of the water tomes (0x2D and 0x2E)
  orbit   orbit_series() : the closed form of the radius / angle of one orb of the table (used on the keys, not on vectors)
The state view S: S.g(addr) 32-bit read, S.p(addr, v) 32-bit write, S.b(addr) byte read, S.j the journal list, S.eff() the answer of the stub of 0x8003BDD8 (0 or a pointer).
Every function is a plain function with its text in this file: the mutation tests (vec_selftest_w2.py) patch the source text."""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import exelib as E

M = 0xFFFFFFFF
HERO = 0x80127D30
STRIDE = 0x294
INUSE, PHASE, COUNTER, HEALCNT = 0x80127164, 0x80127160, 0x8012715C, 0x80127118
COUNT = 0x80134360
TABLE_WATER1, TABLE_WATER2 = 0x80023544, 0x8002357C
DIRX, DIRY = 0x80023654, 0x80023694
CANCEL_TABLE = 0x800233EC
WATER_CANCEL_ENTRY = 0x80035148          # jal 0x80034C54
EMPTY_CANCEL_ENTRY = 0x800351A0          # nothing but the clearing of [0x80127164]


def s32(v):
    v &= M
    return v - (1 << 32) if v & 0x80000000 else v


def slot(i):
    return HERO + STRIDE * i


def u16(a):
    return E.DATA[E.off(a)] | (E.DATA[E.off(a) + 1] << 8)


def mulw(a, b):
    """low 32 bits of a signed product (mult / mflo)"""
    return (s32(a) * s32(b)) & M


# ------------------------------------------------------------------ the guard 0x800351B8 (slope 4 or an animation other than 0x32 / 0x33: general cancel, answer 1)
def guard(S):
    slope = S.g(HERO + 0x18C)
    anim = S.g(HERO + 0x88)
    in_cast = ((anim - 0x32) & M) < 2
    if slope == 4 or not in_cast:
        cancel_general(S)
        return 1
    return 0


# ------------------------------------------------------------------ the general cancel 0x800350C0
def cancel_general(S):
    item = S.g(INUSE)
    if item == 0:
        return
    idx = (item - 0x1F) & M
    if idx < 0x14:
        target = E.u32(CANCEL_TABLE + 4 * idx)
        if target == WATER_CANCEL_ENTRY:
            cancel_water(S)
        elif target != EMPTY_CANCEL_ENTRY:
            raise NotImplementedError('cancel target %#x of the item %#x' % (target, item))
    S.p(INUSE, 0)


# ------------------------------------------------------------------ DestroyEntityNoFx 0x8003A774
def destroy_nofx(S, e):
    effect = S.g(e + 0x1B8)
    S.p(e + 0x10, 4)
    S.p(e + 0x228, M)
    if effect != 0:
        S.p(effect + 0x68, 0)
        S.p(e + 0x1B8, 0)
    carrier = S.g(e + 0x28)
    if carrier != 0:
        S.p(carrier + 0x2C, 0)


# ------------------------------------------------------------------ the cancel 0x80034C54: slots 1..count INCLUDED, the count re-read at every turn
def cancel_water(S):
    if s32(S.g(COUNT)) <= 0:
        return
    i = 1
    while True:
        e = slot(i)
        if S.g(e + 0x68) == 0x13 and S.g(e + 0x10) == 2:
            S.j.append(('effect', 0, 0x1A, 0, S.g(e + 0x114), S.g(e + 0x118), S.g(e + 0x11C)))
            S.eff()
            destroy_nofx(S, e)
        i += 1
        if s32(S.g(COUNT)) < i:
            break


# ------------------------------------------------------------------ the full heal 0x80033274: a0.Hp = a0.HpMax, eight rings at the HERO
def heal_full(S, a0):
    S.p(a0 + 0x14, S.g(a0 + 0x18))
    for ring in range(8):
        S.j.append(('effect', 0, 14, 0, S.g(HERO + 0x114), S.g(HERO + 0x118), (S.g(HERO + 0x11C) + 0x80000) & M))
        fx = S.eff()
        if fx != 0:
            dx = E.s16(DIRX + 2 * (4 * ring))
            dy = E.s16(DIRY + 2 * (4 * ring))
            fly = (8 + 4 * ring) & 31
            S.p(fx + 0x3C, (S.g(fx + 0x3C) + (dx << 11)) & M)
            S.p(fx + 0x40, (S.g(fx + 0x40) + (dy << 11)) & M)
            S.p(fx + 0x5C, 0x30000)
            S.p(fx + 0x54, mulw(E.s16(DIRX + 2 * fly), 448))
            S.p(fx + 0x58, mulw(E.s16(DIRY + 2 * fly), 448))


# ------------------------------------------------------------------ the pilot 0x80035790
def driver(S, item, spawn_ret):
    """item = a0 ; spawn_ret(type) = the pointer the stub of SpawnWarpEntity hands back (0 refused)"""
    phase = s32(S.g(PHASE))
    if phase == 1:
        return phase1(S, item)
    if phase == 0:
        return phase0(S, item, spawn_ret)
    if phase == 2:
        return phase2(S)
    return 0


def phase0(S, item, spawn_ret):
    if guard(S):
        return 1
    base = TABLE_WATER1 if item == 0x2D else TABLE_WATER2
    rec = base
    tick = u16(rec)
    if not s32(S.g(COUNTER)) < tick:
        while True:
            if tick == S.g(COUNTER):
                birth(S, rec, spawn_ret)
            rec += 14
            tick = u16(rec)
            if s32(S.g(COUNTER)) < tick:
                break
    if tick != 0xFFFF:
        return 0
    S.p(HEALCNT, 0)
    S.p(PHASE, (S.g(PHASE) + 1) & M)
    return 0


def birth(S, rec, spawn_ret):
    p0, p1, p2, p3 = E.s16(rec + 2), E.s16(rec + 4), E.s16(rec + 6), E.s16(rec + 8)
    base_angle, duration = E.s16(rec + 10), E.s16(rec + 12)
    orb = spawn_ret(0x13)
    S.j.append(('spawn', HERO, 0, 0x13, S.g(HERO + 0x114), S.g(HERO + 0x118), (S.g(HERO + 0x11C) + 0x80000) & M, 0))
    if orb == 0:
        return
    counter = S.g(COUNTER)
    total = s32(base_angle + s32(mulw(p3, counter)))
    # the remainder of the C: the quotient truncates toward zero, the remainder keeps the sign of the dividend
    quotient = (total + 255) >> 8 if total < 0 else total >> 8
    remainder = total - (quotient << 8)
    S.p(orb + 0x70, 0xFE)
    S.p(orb + 0x274, p0 & M)
    S.p(orb + 0x278, p1 & M)
    S.p(orb + 0x27C, p2 & M)
    S.p(orb + 0x280, p3 & M)
    S.p(orb + 0x284, 1)
    S.p(orb + 0x288, 0)
    S.p(orb + 0x28C, remainder & M)
    S.p(orb + 0x290, (duration - s32(counter)) & M)


def phase1(S, item):
    if guard(S):
        return 1
    n = (S.g(HEALCNT) + 1) & M
    S.p(HEALCNT, n)
    if n == 30:
        if item == 0x2D:
            heal_small_water(S)
            S.j.append(('sound', 0x31))
        else:
            heal_full(S, HERO)
            S.j.append(('sound', 0x30))
    if s32(S.g(HEALCNT)) < 60:
        return 0
    S.p(HERO + 0x88, 0x34)
    S.p(PHASE, (S.g(PHASE) + 1) & M)
    return 0


def heal_small_water(S):
    """the water-1 heal 0x80032F84 is NOT modelled here (h4f1's): any vector that reaches it is skipped by the caller"""
    raise NotImplementedError('0x80032F84')


def phase2(S):
    if S.g(HERO + 0x88) == 0x34:
        return 0
    count = s32(S.g(COUNT))
    if count <= 0:
        return 1
    i = 1
    while True:
        e = slot(i)
        if S.g(e + 0x68) == 0x13 and s32(S.g(e + 0x290)) > 0:
            return 0
        i += 1
        if count < i:
            break
    return 1


# ------------------------------------------------------------------ the orbit of one table row, closed form (C75 0x8007BD8C, orbit branch, Circle never held)
def orbit_series(row, life=None):
    """row = (tick, p0, p1, p2, p3, base, duration) as read from the table ; returns [(k, radius, angle)] for k = 1.. (k = the C75 call number since the birth)
    the birth words : angle = C-remainder(base + p3 * counter, 256), radius 0, mode 1 ; each orbit call : approach r += p2 (+64 when r < p0) or return r -= p2 ; at the arrival r = target and the mode flips."""
    counter, p0, p1, p2, p3, base, duration = row
    total = base + p3 * counter
    ang = total - int(total / 256) * 256        # C remainder
    radius, mode = 0, 1
    out = []
    life = (duration - counter) if life is None else life
    for k in range(1, life):                    # the duration is decremented first: the orbit lasts while it stays > 0
        target = p1 if mode else p0
        if target < radius:
            radius -= p2
            moving = target < radius
        else:
            radius += p2 + (64 if radius < p0 else 0)
            moving = radius < target
        if not moving:
            radius = target
            mode ^= 1
        ang = (ang + p3) & 255
        out.append((k, radius, ang))
    return out
