"""cape_units.py - direct calls of the sand-cape functions on the emulated binary (no tick): the start 0x80034320 (both branches), the driver 0x80035260 (through
the real wrapper 0x8003634C and directly), the cancel 0x800350C0 and the dispatcher 0x8003499C.  The machine state is poked by this file (hero fields, one extra entity
slot); every printed value is what the real code returns / writes.  Nothing here knows an expected value.

usage: python -I runw.py cape_units.py
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import cape_oracle as C
import world as W
from machine import M32

H = C.HERO
STRIDE = W.STRIDE
COUNT = 0x80134360        # last used entity index
START = 0x80034320
DRIVER = 0x80035260
WRAP = 0x8003634C
CANCEL = 0x800350C0
DISPATCH = 0x8003499C


def s32(x):
    x &= M32
    return x - (1 << 32) if x & 0x80000000 else x


def fresh(slope=3, anim=0x22, item=0x20, ground=1, fx=0, fy=0):
    m, meta = C.build(sand=True)
    m.poke(H + 0x18C, slope)
    m.poke(H + 0x88, anim)
    m.poke(C.ITEM_USE, item)
    m.poke(H + 0x144, ground)
    m.poke(H + 0xE4, fx)
    m.poke(H + 0xE8, fy)
    m.poke(COUNT, 0)
    m.journal.clear()
    return m


def sounds(m):
    return [j[2] for j in m.journal if j[1] == 'sound']


def call_start(m):
    m.journal.clear()
    v = m.call(START)
    return s32(v), m.peek(H + 0x88) & M32, sounds(m)


def ent(i):
    return W.ENT0 + STRIDE * i


def put_entity(m, i, status=2, blocked=0, platform=0, flags=0x80, animflags=0, dx=0, dy=0, dz=0, w=100, h=100, d=100):
    """slot i: the fields the start function reads.  Position fields +0x1D8/+0x1DC/+0x1E0 are placed relative to the hero's (hero + (dx, dy, dz)); dimensions +0x1F0/+0x1F4/+0x1F8."""
    e = ent(i)
    m.zero(e, STRIDE)
    hx, hy, hz = m.peeks(H + 0x1D8), m.peeks(H + 0x1DC), m.peeks(H + 0x1E0)
    m.poke(e + 0x10, status)
    m.poke(e + 0x20, blocked)
    m.poke(e + 0x28, platform)
    m.poke(e + 0x6C, flags)
    m.poke(e + 0xB4, animflags)
    m.poke(e + 0x1D8, hx + dx)
    m.poke(e + 0x1DC, hy + dy)
    m.poke(e + 0x1E0, hz + dz)
    m.poke(e + 0x1F0, w)
    m.poke(e + 0x1F4, h)
    m.poke(e + 0x1F8, d)


def main(outdir):
    os.makedirs(outdir, exist_ok=True)
    out = []

    def P(*a):
        s = ' '.join(str(x) for x in a)
        out.append(s)
        print(s)

    m0 = fresh()
    hw, hh, hd = m0.peeks(H + 0x1F0), m0.peeks(H + 0x1F4), m0.peeks(H + 0x1F8)
    hx, hy, hz = m0.peeks(H + 0x1D8), m0.peeks(H + 0x1DC), m0.peeks(H + 0x1E0)
    P('hero ModdedPos (+0x1D8/DC/E0) = %d %d %d ; box (+0x1F0/F4/F8) = %d %d %d ; +0x88=%#x item=%#x +0x144=%d +0x18C=%d' % (hx, hy, hz, hw, hh, hd, m0.peek(H + 0x88), m0.peek(C.ITEM_USE), m0.peeks(H + 0x144), m0.peeks(H + 0x18C)))

    P('')
    P('== FIRST USE (item in use = 0): start conditions')
    for slope in range(0, 8):
        for anim in (0, 1, 2, 0x2B):
            m = fresh(slope=slope, anim=anim, item=0)
            r, a, snd = call_start(m)
            P('slope=%d anim=%#x -> ret=%d anim_after=%#x sounds=%s' % (slope, anim, r, a, snd))

    P('')
    P('== SECOND USE (item in use = 0x20): hero conditions, no other entity')
    for (anim, fx, fy, ground) in [(0x22, 0, 0, 1), (0x23, 0, 0, 1), (0x20, 0, 0, 1), (0x21, 0, 0, 1), (0x24, 0, 0, 1), (0x22, 1, 0, 1), (0x22, 0, 1, 1), (0x22, -1, 0, 1), (0x22, 0, 0, 0), (0x00, 0, 0, 1)]:
        m = fresh(anim=anim, fx=fx, fy=fy, ground=ground)
        r, a, snd = call_start(m)
        P('anim=%#x finalx=%d finaly=%d onGround=%d -> ret=%d anim_after=%#x sounds=%s' % (anim, fx, fy, ground, r, a, snd))
    m = fresh(slope=0)
    r, a, snd = call_start(m)
    P('second use with +0x18C = 0 (slope is NOT tested in the second branch): ret=%d anim_after=%#x sounds=%s' % (r, a, snd))
    m = fresh(slope=4)
    r, a, snd = call_start(m)
    P('second use with +0x18C = 4 (deep water): ret=%d anim_after=%#x sounds=%s' % (r, a, snd))

    P('')
    P('== SECOND USE: the overlap predicate on X (entity 1 present, count=1, Y and Z overlapping exactly, entity box 100 x 100 x 100)')
    P('   hero box width hw=%d' % hw)
    ew = 100
    for dx in [-(ew + 2), -(ew + 1), -ew, -(ew - 1), 0, 1, hw - 1, hw, hw + 1, hw + 2]:
        m = fresh()
        put_entity(m, 1, dx=dx, w=ew, h=100, d=100)
        m.poke(COUNT, 1)
        r, a, snd = call_start(m)
        # entity position = hero + dx, so delta (hero - ent) = -dx
        P('entity.x - hero.x = %d (hero-ent d = %d) -> ret=%d (%s) anim_after=%#x sounds=%s' % (dx, -dx, r, 'BLOCKED' if r == 1 else 'free', a, snd))

    P('')
    P('== SECOND USE: the overlap predicate on Y and on Z (X overlapping exactly)')
    for axis in ('y', 'z'):
        hbox = hh if axis == 'y' else hd
        for d_ in [-102, -101, -100, -99, 0, 1, hbox - 1, hbox, hbox + 1, hbox + 2]:
            m = fresh()
            kw = {'d' + axis if False else 'd' + axis: d_}
            put_entity(m, 1, **kw)
            m.poke(COUNT, 1)
            r, a, snd = call_start(m)
            P('axis %s: entity - hero = %d -> ret=%d (%s)' % (axis, d_, r, 'BLOCKED' if r == 1 else 'free'))

    P('')
    P('== SECOND USE: which entities count (entity 1 overlaps the hero on the three axes; one attribute changed at a time)')
    base = dict(status=2, blocked=0, platform=0, flags=0x80, animflags=0)
    variants = [
        ('baseline (status 2, Collidable 0x80)', {}),
        ('status 3', dict(status=3)), ('status 0', dict(status=0)), ('status 1', dict(status=1)), ('status 4', dict(status=4)), ('status 5', dict(status=5)),
        ('BlockedByEntity (+0x20) != 0', dict(blocked=0x80100000)),
        ('PlatformEntity (+0x28) != 0', dict(platform=0x80100000)),
        ('Flags 0 (no Collidable 0x80)', dict(flags=0)), ('Flags 0x100 only', dict(flags=0x100)), ('Flags 0x80|0x100', dict(flags=0x180)),
        ('AnimFlags 0x80 (NoEntityCollision)', dict(animflags=0x80)), ('AnimFlags 0x40', dict(animflags=0x40)), ('AnimFlags 0x10', dict(animflags=0x10)),
    ]
    for name, ch in variants:
        kw = dict(base); kw.update(ch)
        m = fresh()
        put_entity(m, 1, **kw)
        m.poke(COUNT, 1)
        r, a, snd = call_start(m)
        P('%-40s -> ret=%d (%s)' % (name, r, 'BLOCKED' if r == 1 else 'free'))

    P('')
    P('== SECOND USE: the loop bounds (the blocking entity is in slot k; count = [0x80134360])')
    for (k, cnt) in [(1, 1), (1, 0), (2, 1), (2, 2), (3, 2), (5, 5), (5, 4), (63, 63)]:
        m = fresh()
        put_entity(m, k, w=100, h=100, d=100)
        m.poke(COUNT, cnt)
        r, a, snd = call_start(m)
        P('blocker in slot %d, count=%d -> ret=%d (%s)' % (k, cnt, r, 'BLOCKED' if r == 1 else 'free'))
    m = fresh()
    put_entity(m, 1, w=100, h=100, d=100, dz=-300)
    put_entity(m, 2, w=100, h=100, d=100)
    m.poke(COUNT, 2)
    r, a, snd = call_start(m)
    P('slot 1 clear, slot 2 blocking, count=2 -> ret=%d' % r)

    P('')
    P('== DRIVER 0x80035260 directly (a0 = hero state, ignored by the code)')
    for (anim, ground, slope) in [(0x1F, 1, 3), (0x20, 1, 3), (0x21, 1, 3), (0x22, 1, 3), (0x23, 1, 3), (0x24, 1, 3), (0x25, 1, 3), (0x22, 0, 3), (0x22, 1, 4), (0x22, 0, 4), (0x22, 1, 0), (0x00, 1, 3), (0x00, 0, 3)]:
        m = fresh(slope=slope, anim=anim, ground=ground)
        m.journal.clear()
        v = s32(m.call(DRIVER, 0))
        P('anim=%#x onGround=%d slope=%d -> ret=%d item_after=%#x anim_after=%#x sounds=%s' % (anim, ground, slope, v, m.peek(C.ITEM_USE) & M32, m.peek(H + 0x88) & M32, sounds(m)))

    P('')
    P('== WRAPPER 0x8003634C (the per-tick driver): item in use + counter')
    for (anim, ground, slope) in [(0x22, 1, 3), (0x22, 0, 3), (0x22, 1, 4), (0x00, 1, 3), (0x21, 1, 3)]:
        m = fresh(slope=slope, anim=anim, ground=ground)
        m.poke(C.ITEM_CNT, 5)
        v = s32(m.call(WRAP, 0))
        P('anim=%#x onGround=%d slope=%d -> ret=%d item_after=%#x counter_after=%d anim_after=%#x' % (anim, ground, slope, v, m.peek(C.ITEM_USE) & M32, m.peeks(C.ITEM_CNT), m.peek(H + 0x88) & M32))

    P('')
    P('== CANCEL 0x800350C0 with the cape in use')
    m = fresh(anim=0x22)
    m.call(CANCEL)
    P('item_after=%#x anim_after=%#x forces=(%d,%d) carried(+0x2C)=%#x' % (m.peek(C.ITEM_USE) & M32, m.peek(H + 0x88) & M32, m.peeks(H + 0xC4), m.peeks(H + 0xC8), m.peek(H + 0x2C) & M32))

    P('')
    P('== DISPATCHER 0x8003499C (s0 = current Circle item): the cape start through the real dispatcher')
    for (cur, inuse, slope, anim) in [(0x20, 0, 3, 0), (0x20, 0x20, 3, 0x22), (0x20, 0x1F, 3, 0), (0x20, 0x23, 3, 0x22), (0x28, 0, 3, 0), (0x21, 0, 3, 0), (0x20, 0, 3, 0)]:
        m = fresh(slope=slope, anim=anim, item=inuse)
        m.call(0x8004E4D8, cur)              # SetCurrentItemId
        m.journal.clear()
        v = s32(m.call(DISPATCH))
        P('current item=%#x in use=%#x slope=%d anim=%#x -> ret=%d item_after=%#x anim_after=%#x counter=%d phase=%d sounds=%s' % (
            cur, inuse, slope, anim, v, m.peek(C.ITEM_USE) & M32, m.peek(H + 0x88) & M32, m.peeks(C.ITEM_CNT), m.peeks(C.ITEM_PHASE), sounds(m)))
    open(os.path.join(outdir, 'units.out.txt'), 'w', encoding='utf-8').write('\n'.join(out) + '\n')


if __name__ == '__main__':
    main(sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, 'out_cape'))
