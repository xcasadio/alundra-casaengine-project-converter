"""k_bean_bomb.py - h3e reading, arc 2: a bomb against a Beannoid (the sprite type 335, the page record 79 of the map 14), the WHOLE death on the real code of ALUN_CD.EXE (France).

The method of E20.h3a T0 (scen_zone335.py): a bomb is born POSED by the real SpawnWarpEntity at (300, 300), its fuse shortened to 2 (status 3 at the tick 4, the key's tick 'k+0' is that tick), the Beannoid is born as a
map-page entity (page record 79 of data/map_14.json, installed like scen_zone335.install_map_record) at (300 + dx, 300 + dy), the hero stays at (100, 100).  New here: (1) the loot objects the drawn loot
can make (the global sprites 99 to 102, 111, 114 to 116 = the items 0x45 to 0x48, 0x51, 0x54 to 0x56, record sizes 352-384 bytes) are installed, so the real SpawnWarpEntity can answer when the Beannoid drops
its object; (2) every tick prints what CHANGED on the Beannoid (life, status, animations, flags, the dying byte +0x277, the protection counter +0x1D0), the position when it moved, the sounds, the effects, the
entities born, and the generator (draws per tick); (3) the Beannoid can be put in another animation before the explosion (--anim N), to see that the death does not depend on what it was doing.

usage (from the bench, python -B):  python -B k_bean_bomb.py [--dx DX] [--dy DY] [--anim A] [--ticks N] [--quiet]
"""
import sys
import json
import h3_game as G
from h3_game import *
import scen_zone335 as Z
import bank
import spellworld as SW

LOOT = (99, 100, 101, 102, 111, 114, 115, 116)
RNG = 0x80098708
BX, BY = 300, 300


def arg(name, default):
    return type(default)(sys.argv[sys.argv.index(name) + 1]) if name in sys.argv else default


def build(dx, dy, anim):
    m, STATS = G.make(None, hero_px=(100, 100), indices=(1, 2) + LOOT)
    hdr = Z.install_map_record(m)
    b = G.spawn_global(m, 2, BX, BY)
    t = Z.spawn(m, HERO, 1, Z.IDX, BX + dx, BY + dy, 0)
    assert b and t
    assert m.peeks(t + 0x68) == 335
    m.poke(b + 0x274, 2)
    return m, b, t


def run(dx=0, dy=0, anim=None, nticks=80, quiet=False, out=print):
    m, b, t = build(dx, dy, anim)
    pad = W.Pad()
    slots0 = {i for i in range(1, 64) if m.peeks(W.ent(i) + 0x10) or m.peek(W.ent(i) + 0x68)}
    prev = None
    known = set(slots0)
    log = []
    out('Beannoid slot %#x type %d hp %d  bomb slot %#x  (dx %+d dy %+d, start animation %s)' % (t, m.peeks(t + 0x68), m.peeks(t + 0x14), b, dx, dy, '+0x88=%d' % m.peeks(t + 0x88) if anim is None else anim))
    first_touch = last_alive = None
    for k in range(1, nticks + 1):
        m.tick_no = k
        j0 = len(m.journal)
        rng0 = m.peek(RNG)
        W.tick(m, pad, 0, check_pad=False)
        rng1 = m.peek(RNG)
        if anim is not None and k == 2:
            m.poke(t + 0x88, anim)                     # harness write at the end of the tick 2 (the load program A1 has written 2 at the tick 1): the Beannoid does something else when the bomb goes off
        js = [j for j in m.journal[j0:] if not j[1].startswith('pass_')]
        snd = [x[2] for x in js if x[1] == 'sound' and x[2] != 0]
        fx = [(x[2][1], round(s32(x[2][3]) / 65536, 2), round(s32(x[2][4]) / 65536, 2), round(s32(x[2][5]) / 65536, 2)) for x in js if x[1] == 'effect_3BDD8']
        fx2 = [(x[2][1], round(s32(x[2][3]) / 65536, 2), round(s32(x[2][4]) / 65536, 2), round(s32(x[2][5]) / 65536, 2)) for x in js if x[1] == 'effect_3BE74']
        s = dict(st=m.peeks(t + 0x10), hp=m.peeks(t + 0x14), ta=m.peeks(t + 0x88), ca=m.peeks(t + 0x90), fl=m.peek(t + 0x6C), dy277=m.peek(t + 0x274) >> 24 & 0xFF,
                 prot=m.peeks(t + 0x1D0), touch=m.peek(t + 0x224), hitc=m.peeks(t + 0x220), x=m.peeks(t + 0x114) / 65536, y=m.peeks(t + 0x118) / 65536, z=m.peeks(t + 0x11C) / 65536,
                 bst=m.peeks(b + 0x10), bta=m.peeks(b + 0x88))
        new = []
        for i in range(1, 64):
            e = W.ent(i)
            if e in (b, t):
                continue
            if (m.peeks(e + 0x10) or m.peek(e + 0x68)) and i not in known:
                known.add(i)
                new.append('slot%d(type %d, st %d, kind +0x274=%d, pos (%.2f, %.2f, %.2f))' % (i, m.peeks(e + 0x68), m.peeks(e + 0x10), m.peeks(e + 0x274), m.peeks(e + 0x114) / 65536, m.peeks(e + 0x118) / 65536, m.peeks(e + 0x11C) / 65536))
        parts = []
        if prev is None or any(prev[x] != s[x] for x in ('st', 'hp', 'ta', 'ca', 'fl', 'dy277', 'prot', 'touch', 'hitc')) or snd or fx or fx2 or new or rng0 != rng1 or s['bst'] != prev['bst'] or s['bta'] != prev['bta']:
            parts.append('bean st=%d hp=%d ta=%d ca=%d fl=%#x dying=%d prot=%d touch=%#x hitc=%d' % (s['st'], s['hp'], s['ta'], s['ca'], s['fl'], s['dy277'], s['prot'], s['touch'], s['hitc']))
            parts.append('bomb st=%d ta=%d' % (s['bst'], s['bta']))
        if prev is not None and (prev['x'], prev['y'], prev['z']) != (s['x'], s['y'], s['z']) and (k % 4 == 0 or s['st'] in (0, 4) or parts):
            parts.append('pos=(%.2f, %.2f, %.2f)' % (s['x'], s['y'], s['z']))
        if rng0 != rng1:
            n = 0
            x = rng0
            while x != rng1 and n < 60:
                x = (x * 0x7D2B89DD + 0xE06A02E7) & 0xFFFFFFFF
                n += 1
            parts.append('rng %08X -> %08X (%s draws)' % (rng0, rng1, n if x == rng1 else '?'))
        if snd:
            parts.append('snd=%s' % snd)
        if fx:
            parts.append('fx(3BDD8)=%s' % fx)
        if fx2:
            parts.append('fx(3BE74)=%s' % fx2)
        if new:
            parts.append('NEW ' + ' '.join(new))
        if parts and not quiet:
            out('k%+3d %s' % (k, ' | '.join(parts)))
        if first_touch is None and s['touch'] != 0:
            first_touch = k
        log.append((k, s['st'], s['hp'], s['ta']))
        prev = s
        if k > 30 and s['st'] == 0 and not new and k > (last_alive or 0) + 20:
            break
        if s['st'] != 0:
            last_alive = k
    out('summary: bomb status 3 at k4; first touch k%s; life %d -> %d; the Beannoid status 4 at k%s and gone (0) at k%s' % (
        first_touch, 9, [h for (_, _, h, _) in log][-1], next((k for (k, st, h, ta) in log if st == 4), None), next((k for (k, st, h, ta) in log if st == 0 and k > 10), None)))
    return log


if __name__ == '__main__':
    run(arg('--dx', 0), arg('--dy', 0), (int(sys.argv[sys.argv.index('--anim') + 1]) if '--anim' in sys.argv else None), arg('--ticks', 80), '--quiet' in sys.argv)
