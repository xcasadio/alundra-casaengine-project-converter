"""w2model.py - h4e2 discovery (read-only): MY OWN Python models of the wind-2 functions, written from my capstone listings of ALUN_CD.EXE (France) (../lst/*.txt):
  driver   0x80036218 (phases 0, 1, 2; slope guard 0x800351B8; general cancel 0x800350C0 restricted to the items 0 / 0x32 / the neutral ones)
  cancel   0x80034EC4 (wind 2: the tornado to the status 3 and 16 effects 18 with 3 draws each)
  C65      0x8007AF20 (the tornado) with the target query 0x8003AF70 + sort 0x8003AE04 (the h4b model, re-written in f1model.py of h4d2 and copied here) and the direction function 0x8002E814 PORTED here
           (dirto: the table 0x80022488 and the thresholds 0x80022688 read from the executable), so that nothing of the model comes from the machine.
The models read the machine state through S (a state view with g(addr) / p(addr, v) over 32-bit words, b(addr) over bytes, journal list S.j) and are compared by vec_wind2.py with the REAL MIPS code run by the harness.
`mode` selects the binary query ('binary': bound exclusive, sort from 3 results) or the corrected one ('corrected': inclusive bound, sort from 2 results) - the production defaults of Q-H4B-2 and Q-H4B-3.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import mydis as D

M = 0xFFFFFFFF
ENT0, STRIDE = 0x80127D30, 0x294
HERO = ENT0
INUSE, PHASE, COUNTER = 0x80127164, 0x80127160, 0x8012715C
PTR, IDENT = 0x80127130, 0x80127134            # wind 2 (fire 1: 0x8012711C / 0x80127120)
RNG, COUNT = 0x80098708, 0x80134360
PTRS, KEYS = 0x800CC058, 0x800CC158
SIN256, COS256 = 0x800204F0, 0x800206F0
TABX, TABY = 0x80023654, 0x80023694
WINDOW_X, WINDOW_Y = 0x1400000, 0xF00000


def s32(x):
    x &= M
    return x - (1 << 32) if x & 0x80000000 else x


def s16(x):
    x &= 0xFFFF
    return x - 0x10000 if x & 0x8000 else x


def ent(i):
    return ENT0 + STRIDE * i


def lcg(s):
    return (s * 0x7D2B89DD + 0xE06A02E7) & M


def draw(S, n):
    s = lcg(S.g(RNG))
    S.p(RNG, s)
    return (s * n) >> 32


# ---- GetDirectionToTarget 0x8002E814, ported (listing lst/dirto_8002E814.txt) -------------------------------------------------------------------------------------------------------------
_THR = [D.u32(0x80022688 + 4 * i) for i in range(29)]      # 0xF, 0x1F, ... 0xFFFFFFFF (29 words, then other data)
_TAB = [D.s16(0x80022488 + 2 * i) for i in range(256)]


def dirto(dx, dy):
    """dx, dy: the raw 32-bit differences (any int, taken as signed 32-bit)"""
    dx, dy = s32(dx), s32(dy)
    t0 = (2 if dy < 1 else 0) + (1 if dx < 0 else 0)
    a0 = (-dx) & M if dx < 0 else dx
    a1 = (-dy) & M if dy < 0 else dy
    a3 = a1 if a0 < a1 else a0
    a2 = 0
    if _THR[0] < a3:
        k = 1
        while True:
            a2 = k                      # the addiu is in the delay slot: executed even when the branch falls through
            if not (_THR[k] < a3):
                break
            k += 1
    a0 >>= a2
    a1 >>= a2
    v = _TAB[(a1 << 4) + a0]
    if t0 == 1:
        v = 8 - v
    elif t0 == 0:
        v = v + 0x18
    elif t0 == 2:
        v = 0x18 - v
    else:
        v = v + 8
    return v & 0x1F


# ---- the query 0x8003AF70 and its sort 0x8003AE04 -------------------------------------------------------------------------------------------------------------------------------------------
def hoare(keys, ptrs, lo, hi):
    i, j = lo, hi
    pivot = ((keys[hi] + keys[lo]) & M) >> 1
    while True:
        while keys[i] < pivot:
            i += 1
        while pivot < keys[j]:
            j -= 1
        if i < j:
            keys[i], keys[j] = keys[j], keys[i]
            ptrs[i], ptrs[j] = ptrs[j], ptrs[i]
            i += 1
            j -= 1
            continue
        break
    i -= 1
    if lo < i:
        hoare(keys, ptrs, lo, i)
    if j + 1 < hi:
        hoare(keys, ptrs, j + 1, hi)


def query(S, caller, mask, attr, mode='binary'):
    count = s32(S.g(COUNT))
    keys, ptrs = [], []
    last = count if mode == 'corrected' else count - 1
    for i in range(1, last + 1):
        e = ent(i)
        if e == caller:
            continue
        if ((S.g(e + 0x10) - 2) & M) >= 2:
            continue
        if S.g(e + 0x20) != 0:
            continue
        if (S.g(e + 0x6C) & mask) == 0:
            continue
        if S.g(e + 0x1D0) != 0 or S.g(e + 0x1CC) != 0:
            continue
        if S.g(e + 0xB4) & 0x40:
            continue
        rec = S.g(e + 0x1C4)
        if rec == 0:
            continue
        if (S.b(rec + attr + 2) & 0xC0) == 0x80:
            continue
        dx = s32((S.g(e + 0x114) - S.g(caller + 0x114)) & M) >> 16
        dy = s32((S.g(e + 0x118) - S.g(caller + 0x118)) & M) >> 16
        keys.append((dx * dx + dy * dy) & M)
        ptrs.append(e)
    thr = 2 if mode == 'corrected' else 3
    if len(keys) >= thr:
        hoare(keys, ptrs, 0, len(keys) - 1)
    return keys, ptrs


# ---- the guard, the general cancel, the wind-2 cancel, the driver ---------------------------------------------------------------------------------------------------------------------------
def guard(S, effect_ret):                      # 0x800351B8
    slope = S.g(HERO + 0x18C)
    anim = S.g(HERO + 0x88)
    if slope == 4 or ((anim - 0x32) & M) >= 2:
        cancel_general(S, effect_ret)
        return 1
    return 0


NEUTRAL_ITEMS = (0x20, 0x21, 0x22, 0x24, 0x25, 0x26, 0x27, 0x28, 0x29, 0x2A, 0x2B, 0x31)   # the entries of 0x800233EC that point to 0x800351A0 (read in lst/tables_checked.txt)


def cancel_general(S, effect_ret):             # 0x800350C0, restricted to the items the generators use
    it = S.g(INUSE)
    if it == 0:
        return
    idx = (it - 0x1F) & M
    if idx < 0x14 and it == 0x32:
        cancel_wind2(S, effect_ret)
    elif idx < 0x14 and it not in NEUTRAL_ITEMS:
        raise NotImplementedError('item %#x cancel is another function' % it)
    S.p(INUSE, 0)


def cancel_wind2(S, effect_ret):               # 0x80034EC4 ; effect_ret() -> pointer of the next CreateEffectEntity (0 = a full reservoir), the stub of 0x8003BDD8
    count = s32(S.g(COUNT))
    if count <= 0:
        return
    i = 1
    while True:
        e = ent(i)
        if S.g(e + 0x68) == 0x18 and S.g(e + 0x10) == 2:
            S.p(e + 0x10, 3)
            S.p(e + 0x20, 0)
            for _ in range(16):
                a0 = lcg(S.g(RNG))                       # step 1: the direction r1 = hi(a0 * 0x20)
                a1 = lcg(a0)                             # step 2: the height r2 = hi(a1 * 0x600001)
                S.p(RNG, a0)
                S.p(RNG, a1)
                r1 = (a0 * 0x20) >> 32
                r2 = (a1 * 0x600001) >> 32
                x, y, z = S.g(e + 0x114), S.g(e + 0x118), S.g(e + 0x11C)
                fx = effect_ret()
                S.j.append(('effect', 0, 0x12, 0, x, y, (z + r2) & M))
                if fx:
                    a2 = lcg(S.g(RNG))                   # step 3: the vertical force r3 = hi(a2 * 0x10001)
                    r3 = (a2 * 0x10001) >> 32
                    S.p(fx + 0x54, (D.s16(TABX + 2 * r1) << 9) & M)
                    S.p(fx + 0x58, (D.s16(TABY + 2 * r1) << 9) & M)
                    S.p(fx + 0x5C, (r3 - 0x8000) & M)
                    S.p(RNG, a2)
        i += 1
        count = s32(S.g(COUNT))                          # the count is read again at each pass (lw 0x4360, then slt count, s6)
        if count < i:
            break


def driver(S, spawn_ret, effect_ret):          # 0x80036218 ; spawn_ret(type) -> pointer or 0 (the stub of 0x80039F58)
    ph = s32(S.g(PHASE))
    if ph == 1:
        pass
    elif ph == 0:
        if guard(S, effect_ret):
            return 1
        if S.g(HERO + 0x88) != 0x33:
            return 0
        p = spawn_ret(0x18)
        S.j.append(('spawn', HERO, 0, 0x18, S.g(HERO + 0x114), S.g(HERO + 0x118), S.g(HERO + 0x11C), 0))
        S.p(PTR, p)
        if p == 0:
            return 1
        ident = S.g(p + 4)
        S.p(IDENT, ident)
        S.p(PHASE, (S.g(PHASE) + 1) & M)
        return 0                                         # no passage in the phase 1 in the same tick
    elif ph == 2:
        return 0 if S.g(HERO + 0x88) == 0x34 else 1
    else:
        return 0
    # phase 1
    if guard(S, effect_ret):
        return 1
    p = S.g(PTR)
    if S.g(p + 4) != S.g(IDENT):
        S.p(HERO + 0x88, 0x34)
        S.p(PHASE, (S.g(PHASE) + 1) & M)
    return 0


# ---- C65 0x8007AF20 -----------------------------------------------------------------------------------------------------------------------------------------------------------------------------
def abs32(x):
    """negu on a negative word: -INT_MIN stays INT_MIN"""
    x = s32(x)
    return s32(-x) if x < 0 else x


def c65(S, a0, mode='binary', dirfn=dirto):
    """a0: the tornado. The writes: the arrays of the query (n entries), then, for the FIRST result inside the window, +0xCC and +0xD0 of that result."""
    atk = S.g(a0 + 0x1C8)
    attr = S.b(atk) & 0xF
    keys, ptrs = query(S, a0, 1, attr, mode)
    n = len(keys)
    S.query_calls.append(n)
    for k in range(n):
        S.p(PTRS + 4 * k, ptrs[k])
        S.p(KEYS + 4 * k, keys[k])
    for k in range(n):
        e = ptrs[k]
        dx = (S.g(e + 0x114) - S.g(a0 + 0x114)) & M
        dy = (S.g(e + 0x118) - S.g(a0 + 0x118)) & M
        if WINDOW_X < abs32(dx):                         # slt v0, 0x1400000, v1 (signed)
            continue
        if WINDOW_Y < abs32(dy):
            continue
        d = dirfn(dx, dy)
        idx = (d + 0x14) & 0x1F
        c = D.s16(COS256 + 16 * idx)
        s = D.s16(SIN256 + 16 * idx)
        S.p(e + 0xCC, ((c * 3) << 8) & M)
        S.p(e + 0xD0, (s << 9) & M)
        return
