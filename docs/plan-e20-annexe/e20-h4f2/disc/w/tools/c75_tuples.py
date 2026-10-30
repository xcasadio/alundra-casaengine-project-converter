"""c75_tuples.py - h4f2 discovery (read-only): the REAL C75 (0x8007BD8C) called tick after tick on an entity carrying the birth words of EACH of the six rows of the table 0x8002357C (as the pilot writes them), against my closed form
(w2model.orbit_series) and the push relation, then through the release and the flight.  The hero is still (the push relation is then X_hero + 3 sin r), the pad word [0x80126F28] is 0 (Circle not held) or held for chosen calls.
It is the vector-level check that the eau-2 parameter families (p2 = 0 with p0 = p1, the radius that never moves again ; p3 = -6 and a NEGATIVE angle word at birth) are covered, which the 4 050 random C75 vectors of h4f1 only touch by chance.
usage: python -B c75_tuples.py     (from w/tools ; python -B)"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'vech'))
sys.path.insert(0, HERE)
import vtrace as V
from machine import s32, M32
import exelib as E
import w2model as W

HERO = 0x80127D30
ENT0, STRIDE = HERO, 0x294
ent = lambda i: ENT0 + STRIDE * i
SIN = [E.s16(0x800204F0 + 2 * i) for i in range(256)]
COS = [E.s16(0x800206F0 + 2 * i) for i in range(256)]
DIRX = [E.s16(0x80023654 + 2 * i) for i in range(32)]
DIRY = [E.s16(0x80023694 + 2 * i) for i in range(32)]

rows = []
k = 0
while W.u16(W.TABLE_WATER2 + 14 * k) != 0xFFFF:
    a = W.TABLE_WATER2 + 14 * k
    rows.append((W.u16(a), E.s16(a + 2), E.s16(a + 4), E.s16(a + 6), E.s16(a + 8), E.s16(a + 10), E.s16(a + 12)))
    k += 1

bad = 0
total = 0
for (counter, p0, p1, p2, p3, base, duration) in rows:
    m = V.TM()
    # the hero, still
    m.poke(HERO + 0x114, 100 << 16)
    m.poke(HERO + 0x118, 100 << 16)
    m.poke(HERO + 0x11C, 1)
    m.poke(HERO + 0xC4, 0)
    m.poke(HERO + 0xC8, 0)
    m.poke(0x80134360, 0)                  # no entity: the release query finds nobody
    a0 = ent(3)
    # the birth words exactly as the pilot writes them (counter = the item counter at the birth)
    total_angle = base + p3 * counter
    q = int(total_angle / 256)
    ang0 = total_angle - q * 256
    m.poke(a0 + 0x114, 100 << 16)
    m.poke(a0 + 0x118, 100 << 16)
    m.poke(a0 + 0x11C, 1 + 0x80000)
    m.poke(a0 + 0x274, p0 & M32)
    m.poke(a0 + 0x278, p1 & M32)
    m.poke(a0 + 0x27C, p2 & M32)
    m.poke(a0 + 0x280, p3 & M32)
    m.poke(a0 + 0x284, 1)
    m.poke(a0 + 0x288, 0)
    m.poke(a0 + 0x28C, ang0 & M32)
    m.poke(a0 + 0x290, (duration - counter) & M32)
    m.poke(a0 + 0x6C, 0x32034)
    atk = 0x801E7800
    m.poke8(atk, 0x09)
    m.poke(a0 + 0x1C8, atk)
    m.poke(0x80126F28, 0)
    m.poke(0x80098708, 0x12345678)
    series = W.orbit_series((counter, p0, p1, p2, p3, base, duration))
    ok_orbit = 0
    prev = (100 << 16, 100 << 16)
    for kk, r_m, a_m in series:
        m.call(0x8007BD8C, a0)
        r_b, a_b, d_b = s32(m.peek(a0 + 0x288)), s32(m.peek(a0 + 0x28C)), s32(m.peek(a0 + 0x290))
        push_x, push_y = s32(m.peek(a0 + 0xCC)), s32(m.peek(a0 + 0xD0))
        ex_x = s32((100 << 16) + 3 * SIN[a_m] * r_m + 0 - prev[0])
        ex_y = s32((100 << 16) + 2 * COS[a_m] * r_m + 0 - prev[1])
        total += 1
        if (r_b, a_b) != (r_m, a_m) or (push_x, push_y) != (ex_x, ex_y) or d_b != duration - counter - kk:
            bad += 1
            if bad <= 5:
                print('   MISMATCH row', counter, 'call', kk, (r_b, a_b, d_b, push_x, push_y), '!=', (r_m, a_m, duration - counter - kk, ex_x, ex_y))
        # the orb is moved by the push (unblocked, no force of its own): the next push starts from the new position
        prev = (prev[0] + push_x, prev[1] + push_y)
        m.poke(a0 + 0x114, prev[0] & M32)
        m.poke(a0 + 0x118, prev[1] & M32)
        ok_orbit += 1
    # the release call (duration reaches 0): the REAL code draws the direction (nobody to aim at), sets the flags and the Z force, and copies the speed to the push
    m.call(0x8007BD8C, a0)
    flags, fz = m.peek(a0 + 0x6C), s32(m.peek(a0 + 0xB8))
    d0 = s32(m.peek(a0 + 0x290))
    sx, sy = s32(m.peek(a0 + 0x274)), s32(m.peek(a0 + 0x278))
    cx, cy = s32(m.peek(a0 + 0xCC)), s32(m.peek(a0 + 0xD0))
    dirs = [d for d in range(32) if (DIRX[d] << 8, DIRY[d] << 8) == (sx, sy)]
    ok_rel = (d0 == 0 and flags == (0x32034 | 0x2130) and fz == 0xA0000 and (cx, cy) == (sx, sy) and len(dirs) >= 1)
    total += 1
    if not ok_rel:
        bad += 1
        print('   RELEASE MISMATCH row', counter, (d0, hex(flags), fz, (sx, sy), (cx, cy), dirs))
    # one more tick (the Circle not held): the duration goes to -1, the flight copies the speed again
    m.call(0x8007BD8C, a0)
    ok_fl = (s32(m.peek(a0 + 0x290)) == -1 and (s32(m.peek(a0 + 0xCC)), s32(m.peek(a0 + 0xD0))) == (sx, sy))
    total += 1
    if not ok_fl:
        bad += 1
        print('   FLIGHT MISMATCH row', counter)
    # the defect D-W1 on the real code: at the release tick the duration stays 0 ; with the Circle held at the next tick (no decrement) the release runs AGAIN
    m2 = V.TM()
    print('row (tick %3d p0 %4d p1 %4d p2 %3d p3 %3d base %3d dur %3d): birth angle word %d ; %d orbit calls (radius/angle/push 0 mismatch if no MISMATCH line) ; release: flags %s ForceZ %#x direction index %s ; flight duration -1: %s' % (
        counter, p0, p1, p2, p3, base, duration, ang0, ok_orbit, hex(flags), fz, dirs[:1], ok_fl))

# D-W1 on the real code, once (the same for all rows): duration 0 + Circle held at the next call -> the release runs again
m = V.TM()
a0 = ent(3)
for off, val in ((0x114, 100 << 16), (0x118, 100 << 16), (0x11C, 1 + 0x80000), (0x274, 3584), (0x278, 3584), (0x27C, 0), (0x280, 8), (0x284, 1), (0x288, 3584), (0x28C, 7), (0x290, 1), (0x6C, 0x32034)):
    m.poke(a0 + off, val & M32)
m.poke(HERO + 0x114, 100 << 16)
m.poke(HERO + 0x118, 100 << 16)
m.poke(HERO + 0x11C, 1)
m.poke(0x80134360, 0)
atk = 0x801E7800
m.poke8(atk, 0x09)
m.poke(a0 + 0x1C8, atk)
m.poke(0x80098708, 0x12345678)
m.poke(0x80126F28, 0)
m.call(0x8007BD8C, a0)                         # release (1 -> 0 -> release)
s_after = m.peek(0x80098708)
fz1 = s32(m.peek(a0 + 0xB8))
m.poke(a0 + 0xB8, 0x1111)                      # a marker: a second release would overwrite it with 0xA0000
m.poke(0x80126F28, 0x20)                       # the Circle held: no decrement, the duration is still 0
m.call(0x8007BD8C, a0)
again = s32(m.peek(a0 + 0xB8)) == 0xA0000 and m.peek(0x80098708) != s_after
print('D-W1 on the real C75: after the release the duration is %d ; with the Circle held the next call releases AGAIN (ForceZ rewritten, a new draw): %s' % (s32(m.peek(a0 + 0x290)), again))
m.poke(a0 + 0xB8, 0x2222)
m.poke(0x80126F28, 0)
m.call(0x8007BD8C, a0)                         # Circle released: duration -1 -> flight, no release
print('   Circle released at the third call: duration %d, ForceZ marker kept: %s' % (s32(m.peek(a0 + 0x290)), s32(m.peek(a0 + 0xB8)) == 0x2222))
print('TOTAL calls checked %d, mismatches %d' % (total, bad))
