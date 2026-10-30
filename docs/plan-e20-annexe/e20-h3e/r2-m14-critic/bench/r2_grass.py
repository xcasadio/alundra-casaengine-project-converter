"""r2_grass.py - h3e round 2, arc (3): the grass of the map 14 cut by a bomb POSED by the interface, on the REAL cells (a rewrite of the critic's c_grass_seed.py with the hero at a WRITTEN pixel and every position an argument).

The bomb is born by the real SpawnWarpEntity (page 0, global sprite 2) at (PX, PY, PZ = the height of its cell), put to status 3 by the harness at the end of the tick K = 5 (the key's tick 0), the generator is set to the seed at that
same moment (so the tick K + 1 starts from it), and the PER-FRAME STEP of the binary (0x8002BD0C: s <- s * 0x7D2B89DD + 0xE06A02E7) is added after every tick (after rng1, before the next rng0) unless --nopf.
Every bush cell of the map (walkability bit 0x02, 179 cells) is watched: a cell word that changes is a cell cut. Loot objects installed: the global sprites 99 to 102, 111, 114 to 116 (the items 0x45 to 0x48, 0x51, 0x54 to 0x56).
usage: python -B r2_grass.py --hero HX HY --bomb PX PY [--seed S] [--nopf] [--others] [--ticks N]"""
import sys
import r2lib as L
from r2lib import *


def arg(name, n, default=None):
    if name not in sys.argv:
        return default
    i = sys.argv.index(name)
    return [int(v, 0) for v in sys.argv[i + 1:i + 1 + n]]


def run(hero, bomb, seed=0x12345678, K=5, N=80, pf=True, out=print, extra=None, bomb_z=None, hero_dir='down', world_seed=0x12345678, others=False, skip=(10, 21, 22, 23, 24), post_world=None, after_tick=None):
    glob = sorted({p['idx'] for p in placements() if p['idx'] not in MAP_RECORD_IDX}) if others else []
    m, cells = make_world(14, hero, hero_dir, seed=world_seed, indices=tuple(sorted(set((1, 2, 25) + LOOT + tuple(extra or ()) + tuple(glob)))))
    if others:
        install_map_records(m)
        ents = spawn_placements(m, [p['rec'] for p in placements()], skip=skip)
        out('SETUP the real placements spawned before the bomb: %s' % sorted(ents))
    _, by = mapcells(14)
    bz = bomb_z if bomb_z is not None else L.zpx(cells, bomb[0], bomb[1])
    b = spawn_page(m, 0, 2, bomb[0], bomb[1], bz)
    assert b
    m.poke(b + 0x274, 240)
    if post_world:
        post_world(m)
    GRID = sorted(c for c, t in by.items() if t['Walkability'] & 2)

    def cellword(c, r):
        return m.peek(W.TILES + 0x604 + r * W.ROW + c * 8) & 0xFFFF
    state = {c: cellword(*c) for c in GRID}
    used0 = live_slots(m)
    out('SETUP map 14 real cells ; hero (%d, %d, z %.1f) tile (%d, %d) ; bomb (%d, %d, z %d) tile (%d, %d) slot %#x ; bush cells of the whole map: %d ; K = %d ; seed %#x ; per-frame step %s ; slots in use besides the hero: %d' % (
        hero[0], hero[1], m.peeks(HERO + 0x11C) / 65536, hero[0] // 24, hero[1] // 16, bomb[0], bomb[1], bz, bomb[0] // 24, bomb[1] // 16, b, len(GRID), K, seed, 'on' if pf else 'OFF', len(used0)))
    pad = W.Pad()
    known = set(used0)
    cut_all = []
    births = []
    rows = []
    t_free = None
    hp0 = m.peeks(HERO + 0x14)
    hurt = None
    for t in range(1, K + N + 1):
        m.tick_no = t
        j0 = len(m.journal)
        rng0 = m.peek(RNG)
        W.tick(m, pad, 0, check_pad=False)
        rng1 = m.peek(RNG)
        if after_tick:
            after_tick(m, t)
        snd, fx, fx2 = snd_fx(m, j0)
        if t == K:
            m.poke(b + 0x10, 3)
            m.poke(RNG, seed)
            known = live_slots(m)
            state = {c: cellword(*c) for c in GRID}
            continue
        if t < K:
            if pf:
                m.poke(RNG, step(rng1))
            continue
        now = {c: cellword(*c) for c in GRID}
        cut = sorted(c for c in GRID if now[c] != state[c])
        state = now
        cut_all += [(t - K, c) for c in cut]
        new = []
        for i in range(1, 64):
            e = W.ent(i)
            if (m.peeks(e + 0x10) or m.peek(e + 0x68)) and i not in known:
                known.add(i)
                new.append((i, m.peeks(e + 0x68), m.peeks(e + 0x10), m.peeks(e + 0x274), round(m.peeks(e + 0x114) / 65536, 2), round(m.peeks(e + 0x118) / 65536, 2), round(m.peeks(e + 0x11C) / 65536, 2)))
                births.append((t - K, new[-1]))
        bs = (m.peeks(b + 0x10), m.peeks(b + 0x88), 1 if m.peek(b + 0x1D4) else 0)
        hp = m.peeks(HERO + 0x14)
        if hp != hp0 and hurt is None:
            hurt = (t - K, hp)
        if cut or fx or snd or new or rng0 != rng1 or t - K in (1, 17, 32, 53, 54):
            line = 'k%+4d rng0=%08X rng1=%08X draws=%d bomb(st,tanim,box)=%s hero(hp)=%d' % (t - K, rng0, rng1, draws(rng0, rng1), bs, hp)
            if cut:
                line += ' cut=%s' % cut
            if fx:
                line += ' fx=%s' % fx
            if snd:
                line += ' snd=%s' % snd
            if new:
                line += ' NEW(slot,type,st,kind274,x,y,z)=%s' % new
            out(line)
            rows.append((t - K, rng0, rng1, draws(rng0, rng1), cut, fx, snd, new))
        if pf:
            m.poke(RNG, step(rng1))
        if bs[0] == 0 and t - K > 56:
            t_free = t - K
            break
    out('cells cut (k, (col,row)): %s' % cut_all)
    out('cells cut, sorted (col,row): %s count %d' % (sorted(c for _, c in cut_all), len(cut_all)))
    out('entities born after the status 3 (k, (slot,type,st,kind,x,y,z)): %s' % births)
    out('hero hp %d -> %d ; first change %s' % (hp0, m.peeks(HERO + 0x14), hurt))
    return dict(cuts=cut_all, births=births, rows=rows, hurt=hurt, hp_end=m.peeks(HERO + 0x14))


if __name__ == '__main__':
    hero = arg('--hero', 2)
    bomb = arg('--bomb', 2)
    sd = arg('--seed', 1)
    nt = arg('--ticks', 1)
    run(hero, bomb, seed=sd[0] if sd else 0x12345678, N=nt[0] if nt else 80, pf='--nopf' not in sys.argv, others='--others' in sys.argv)
