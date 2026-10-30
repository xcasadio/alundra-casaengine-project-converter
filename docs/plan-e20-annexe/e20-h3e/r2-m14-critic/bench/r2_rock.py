"""r2_rock.py - h3e round 2, arc (4): the rock of the map 14 approached from the EAST (y = 408, facing WEST), the INTEGRATED key: the throw (real MovePlayer, real C62, real cells), the hurt of the thrower, the real opcode 0x95 on the
map program's operands after every tick, then the rock's program C[14] played tick by tick by the harness with the binary's physics underneath, and the child (the record 23, the global sprite 115 = the medium heart, item 0x55).

WHAT THE HARNESS PLAYS (it writes nothing else): the pad (Left held for the ticks 1 to 3, Circle at the tick 4, Square at the tick SQ = 50, then the optional walk script); the program of the rock, as the bytecode makes it (C[14], octets 488 to 543),
with P the tick at which the program SEES Result = 1 (the Result read after the tick t is what the program of the tick t + 1 sees, reading K3):
   P        0x4B passes, 0x8E (camera sway start) ;  P + 25  0x8F, 0x8B: the child is born (the real SpawnWarpEntity of the sprite 115 at the block: (228, 408), z = 9 << 20 + 1 raw = the top of the rock) ;
   P + 26   0x5B [137, 1, 96]: animation 1 + direction = the REAL resolver 0x8003CFC8 mode 3 (toward the hero) ; 0x5E [137, 0, 32]: ForceZ = 0x200000 ;
   P + 27 ... 0x8D polls each tick: Result 1 when the child's PosZ <= its terrain + 1 (raw, on the state of the end of the previous tick) ; then 0x59 [137, 0]: animation 0.
The binary's physics (hop, landing), the hero (hurt, recoil, pickup), the pickup code and its heal are the oracle's own.
usage: python -B r2_rock.py HX [HY=408] [--sq N] [--walk FROM TO DIR ...] [--quiet] [--pf]
"""
import sys
import r2lib as L
from r2lib import *
import k_rock95 as R

CHILD = 115
BLOCK = (228, 408, 9 << 20)          # x, y, z raw: the block of the record 14 (XPos 18, YPos 50), resting on the rock cells of height byte 9


def run(HX, HY=408, SQ=50, walk=(), pf=False, out=print, quiet=False, dirn='left', tail=140, child_on=True, hp0=10, extra_indices=(), post_world=None, after_tick=None, seed_k=None):
    mapid = 14
    cells, by = mapcells(mapid)
    m, STATS = G.make(0x23, hero_px=(HX, HY), cells=cells, hero_dir=G.DIRS[dirn], indices=(1, 2, CHILD) + tuple(extra_indices), hp=hp0)
    hz = cells(HX // 24, HY // 16)[0] << 20
    m.poke(HERO + 0x11C, hz + 1)
    m.poke(HERO + 0x14, hp0)                                      # harness write: the hero's current life (G.make ignores its hp argument)
    op = R.OPERANDS[mapid]
    for i, v in enumerate(op + [0xFF]):
        m.poke8(R.PROG + i, v)
    m.poke(R.PCCELL, R.PROG)
    m.zero(R.STATE, 0x40)
    hold = G.HOLD[dirn]
    if post_world:
        post_world(m)
    pad = W.Pad()
    bomb = None
    t3 = None
    first95 = None
    P = None
    child = None
    ev = dict(hurt=None, hp0=m.peeks(HERO + 0x14), hp_hist=[], bomb_rest=None, K=None, res1=None, seen=None, birth=None, pokes=None, landed=None, picked=None, child_path=[], hero_path=[], heal=None, snd=[], hop_dir=None, child_birth_pos=None, child_slot=None)
    prev_hp = ev['hp0']
    child_st_prev = None
    last_event_t = 0
    for t in range(1, SQ + 360):
        h = 0
        if t <= 3:
            h |= hold
        if t == 4:
            h |= G.CIRCLE
        if t == SQ:
            h |= G.SQUARE
        for (a, b2, d) in walk:
            if a <= t <= b2:
                h |= G.HOLD[d]
        m.tick_no = t
        # ---- the program of the rock, before the tick (the events pass) ----
        if P is not None and child_on:
            if t == P:
                ev['sway'] = t
            if t == P + 25:
                child = G.spawn_global(m, CHILD, BLOCK[0], BLOCK[1], BLOCK[2] + 1)
                ev['birth'] = t
                ev['child_slot'] = child
                ev['child_birth_pos'] = (m.peeks(child + 0x114) / 65536, m.peeks(child + 0x118) / 65536, m.peeks(child + 0x11C) / 65536, m.peeks(child + 0x10), m.peeks(child + 0x274))
            if t == P + 26 and child:
                dirv = m.call(0x8003CFC8, child, 96) & 0xFFFFFFFF
                m.poke(child + 0x88, 1)
                m.poke(child + 0x8C, dirv)
                m.poke(child + 0xB8, 0x200000)
                ev['pokes'] = t
                ev['hop_dir'] = dirv
            if child and ev['pokes'] and t >= P + 27 and ev['landed'] is None and m.peeks(child + 0x10) != 0:
                if m.peeks(child + 0x11C) <= m.peeks(child + 0x138) + 1:
                    ev['landed'] = t
                    m.poke(child + 0x88, 0)
        j0 = len(m.journal)
        W.tick(m, pad, h, check_pad=False)
        if after_tick:
            after_tick(m, t)
        snd = [x[2] for x in m.journal[j0:] if x[1] == 'sound' and x[2] != 0]
        if snd:
            ev['snd'].append((t, snd))
        if pf:
            m.poke(RNG, step(m.peek(RNG)))
        hp = m.peeks(HERO + 0x14)
        if hp != prev_hp:
            ev['hp_hist'].append((t, hp))
            if ev['hurt'] is None and hp < ev['hp0']:
                ev['hurt'] = (t, hp)
            prev_hp = hp
        if bomb is None:
            for i in range(1, 8):
                e = W.ent(i)
                if m.peeks(e + 0x68) == 2 and m.peeks(e + 0x10):
                    bomb = e
        if bomb:
            st = m.peeks(bomb + 0x10)
            res = R.call95(m, bomb) if st else 0
            if st == 3 and t3 is None:
                t3 = t
                ev['K'] = t
                ev['bomb_at_K'] = (round(m.peeks(bomb + 0x114) / 65536, 4), round(m.peeks(bomb + 0x118) / 65536, 4), round(m.peeks(bomb + 0x11C) / 65536, 4))
                if seed_k is not None:
                    m.poke(RNG, seed_k)                       # harness write: the generator at the seed at the end of the tick K (the tick K + 1 starts from it), like the grass key
            if st == 0 and t3 is not None and ev['bomb_rest'] is None:
                pass
            if st in (2, 3) and ev['bomb_rest'] is None and m.peeks(bomb + 0x144) and not m.peeks(bomb + 0x28):
                ev['bomb_rest'] = (m.peeks(bomb + 0x114) / 65536, m.peeks(bomb + 0x118) / 65536, m.peeks(bomb + 0x11C) / 65536, t)
            if res == 1 and first95 is None:
                first95 = t
                ev['res1'] = t
                P = t + 1
                ev['seen'] = P
        # ---- the traces ----
        K = ev['K']
        if ev['hurt'] and ev.get('free') is None and t > ev['hurt'][0] and m.peeks(HERO + 0x88) == 0 and m.peeks(HERO + 0x10) == 2:
            ev['free'] = (t, round(m.peeks(HERO + 0x114) / 65536, 2), round(m.peeks(HERO + 0x118) / 65536, 2))
        if ev['hurt'] and ev.get('heal') is None and hp > ev['hurt'][1]:
            ev['heal'] = (t, hp)
        if t3 is not None:
            hero_now = (round(m.peeks(HERO + 0x114) / 65536, 2), round(m.peeks(HERO + 0x118) / 65536, 2), round(m.peeks(HERO + 0x11C) / 65536, 2), m.peeks(HERO + 0x10), m.peeks(HERO + 0x88), hp)
            if not ev['hero_path'] or ev['hero_path'][-1][1:] != hero_now:
                ev['hero_path'].append((t,) + hero_now)
        if child:
            cst = m.peeks(child + 0x10)
            cpos = (round(m.peeks(child + 0x114) / 65536, 3), round(m.peeks(child + 0x118) / 65536, 3), round(m.peeks(child + 0x11C) / 65536, 3), cst, m.peeks(child + 0x144), m.peeks(child + 0x88))
            ev['child_path'].append((t,) + cpos)
            if ev['pokes'] and t > ev['pokes'] + 3 and ev.get('landing') is None and cst == 2 and m.peeks(child + 0x144):
                ev['landing'] = (t, cpos[0], cpos[1], cpos[2])
            if cst in (0, 4) and ev['picked'] is None and ev['birth'] is not None and t > ev['birth']:
                ev['picked'] = (t, cst, hp)
        if ev['picked'] is not None and t > ev['picked'][0] + 6:
            break
        if P is not None and child_on is False and t > P + 40:
            break
        if t3 is not None and t > t3 + 200 and (child is None or ev['picked'] is not None or t > (P or t3) + 140):
            break
    return ev


def report(ev, HX, out=print):
    K = ev['K']

    def r(t):
        return ('K%+d (t%d)' % (t - K, t)) if (t is not None and K is not None) else str(t)
    out('INTEGRATED KEY departure x=%d y=408 facing west, throw at tick 50 (Square), K = t%s' % (HX, K))
    out('  bomb at rest (x, y, z, tick) = %s ; at K (x, y, z) = %s' % (ev['bomb_rest'], ev.get('bomb_at_K')))
    out('  0x95 first Result 1 after the tick %s ; seen by the program P = %s' % (r(ev['res1']), r(ev['seen'])))
    out('  hero hp: start %d ; changes (tick, hp) %s ; first hurt %s' % (ev['hp0'], [(r(a), b) for a, b in ev['hp_hist']], (r(ev['hurt'][0]), ev['hurt'][1]) if ev['hurt'] else None))
    out('  0x8E sway at P = %s ; child born (0x8B) at P+25 = %s at (x, y, z px, status, kind) %s' % (r(ev.get('sway')), r(ev['birth']), ev['child_birth_pos']))
    out('  0x5B/0x5E at P+26 = %s ; resolver direction (toward the hero) = %s ; 0x8D passes at (the poll tick) %s = P+%s' % (r(ev['pokes']), ev['hop_dir'], r(ev['landed']), (ev['landed'] - ev['seen']) if ev['landed'] and ev['seen'] else None))
    out('  child landing (first tick on the ground: tick, x, y, z) = %s ; hero free again (animation 0) = %s ; heal (first hp rise: tick, hp) = %s' % (ev.get('landing'), ev.get('free'), ev.get('heal')))
    out('  child picked up (status 0/4) at %s (status, hero hp then) %s' % (r(ev['picked'][0]) if ev['picked'] else 'never', ev['picked'][1:] if ev['picked'] else None))
    if ev['hero_path']:
        hp = ev['hero_path']
        out('  hero path (tick, x, y, z, status, animation, hp), changes only, first 40:')
        for row in hp[:40]:
            out('    t%d %s' % (row[0], row[1:]))
    out('  child path (tick, x, y, z, status, ground, target animation), changes of status or every 4th tick:')
    last = None
    for row in ev['child_path']:
        if last is None or row[4] != last[4] or row[5] != last[5] or (row[0] - ev['birth']) % 4 == 0 or row is ev['child_path'][-1]:
            out('    t%d (P+%d) %s' % (row[0], row[0] - ev['seen'], row[1:]))
        last = row
    hp_end = ev['hero_path'][-1] if ev['hero_path'] else None
    hz = ev['hero_path'][0] if ev['hero_path'] else None
    out('ONELINE x=%d K=t%s bomb_K=%s P=K%+d hurt=%s hero_free=%s landing=%s 0x8D=K%s heal=%s picked=%s hero_end=%s' % (
        HX, K, ev.get('bomb_at_K'), ev['seen'] - K, (('K%+d' % (ev['hurt'][0] - K), ev['hurt'][1]) if ev['hurt'] else None),
        (('K%+d' % (ev['free'][0] - K),) + ev['free'][1:]) if ev.get('free') else None, (('K%+d' % (ev['landing'][0] - K),) + ev['landing'][1:]) if ev.get('landing') else None,
        ('%+d' % (ev['landed'] - K)) if ev['landed'] else None, (('K%+d' % (ev['heal'][0] - K), ev['heal'][1]) if ev.get('heal') else None),
        (('K%+d' % (ev['picked'][0] - K), ev['picked'][1]) if ev['picked'] else None), hp_end))
    out('  sounds (tick, ids) after the throw: %s' % [(r(a), b) for a, b in ev['snd'] if a >= (K or 0)][:20])


if __name__ == '__main__':
    HX = int(sys.argv[1])
    HY = int(sys.argv[2]) if len(sys.argv) > 2 and sys.argv[2].lstrip('-').isdigit() else 408
    SQ = int(sys.argv[sys.argv.index('--sq') + 1]) if '--sq' in sys.argv else 50
    walk = []
    if '--walk' in sys.argv:
        i = sys.argv.index('--walk') + 1
        while i + 2 < len(sys.argv) and sys.argv[i].isdigit():
            walk.append((int(sys.argv[i]), int(sys.argv[i + 1]), sys.argv[i + 2]))
            i += 3
    hp0 = int(sys.argv[sys.argv.index('--hp0') + 1]) if '--hp0' in sys.argv else 10
    ev = run(HX, HY, SQ=SQ, walk=walk, pf='--pf' in sys.argv, hp0=hp0)
    report(ev, HX)
