"""r2_bean.py - h3e round 2, arc (1): the Beannoid (page record 79 of the map 14, the record 1 of the placements) killed by ONE bomb, on the REAL cells of the map 14.

Written geometry (every pixel is an argument, printed in the first line): the bomb is posed by the real SpawnWarpEntity (page 0, global sprite 2) at (PX, PY, PZ) with its fuse shortened to 2 (status 3 at the tick 4: the key's K, as in k_bean_bomb.py / K4);
the Beannoid is born by the real SpawnWarpEntity (page 1, index 79, installed like scen_zone335.install_map_record) at (BX, BY, BZ); the hero (Alundra) stands at (HX, HY) on its cell and does nothing (pad 0).
The per-frame step of the binary (0x8002BD0C: s <- s * 0x7D2B89DD + 0xE06A02E7) is added after every tick unless --nopf (K4 did not have it).
Nothing else is written. Ticks printed: absolute (t) and relative to K (K+n).

usage: python -B r2_bean.py --hero HX HY --bean BX BY [--bean-z Z] --bomb PX PY [--bomb-z Z] [--anim A] [--ticks N] [--seed S] [--seed-death S] [--nopf] [--quiet]
  --seed S        the generator is set to S just BEFORE the creation of the world (the roll of 0x80032A40 at the creation of the Beannoid draws from it)
  --seed-death S  the generator is set to S at the end of the tick K+30 (after the creation; to test that the death does not draw the drop)
"""
import sys
import r2lib as L
from r2lib import *


def arg(name, n, default=None):
    if name not in sys.argv:
        return default
    i = sys.argv.index(name)
    return [int(v, 0) for v in sys.argv[i + 1:i + 1 + n]]


def run(hero, bean, bomb, bean_z=None, bomb_z=None, anim=None, nticks=90, seed=0x12345678, seed_death=None, pf=True, quiet=False, out=print, mapid=14, seed_before_bean=None, extra_indices=(), post_world=None, after_tick=None):
    """returns a dict of the measured facts"""
    m, cells = make_world(mapid, hero, 'down', seed=seed, indices=(1, 2) + LOOT + tuple(extra_indices))
    Z.install_map_record(m)
    bz = bomb_z if bomb_z is not None else L.zpx(cells, bomb[0], bomb[1])
    nz = bean_z if bean_z is not None else L.zpx(cells, bean[0], bean[1])
    hero_z = m.peeks(HERO + 0x11C) / 65536
    b = spawn_page(m, 0, 2, bomb[0], bomb[1], bz)
    if seed_before_bean is not None:
        m.poke(RNG, seed_before_bean)
    rng_before_bean = m.peek(RNG)
    t = spawn_page(m, 1, Z.IDX, bean[0], bean[1], nz)
    rng_after_bean = m.peek(RNG)
    assert b and t
    assert m.peeks(t + 0x68) == 335
    m.poke(b + 0x274, 2)                                   # fuse 2: status 3 at the tick 4
    if post_world:
        post_world(m)
    out('SETUP map %s cells real; hero (%d, %d, z %.1f px, cell height byte %d) ; Beannoid page 79 at (%d, %d, z %d px) tile (%d, %d) ; bomb at (%d, %d, z %d px) tile (%d, %d) ; seed %08X, per-frame step %s' % (
        mapid, hero[0], hero[1], hero_z, cells(hero[0] // 24, hero[1] // 16)[0], bean[0], bean[1], nz, bean[0] // 24, bean[1] // 16, bomb[0], bomb[1], bz, bomb[0] // 24, bomb[1] // 16, seed, 'on' if pf else 'OFF'))
    out('SETUP creation of the Beannoid: generator %08X -> %08X (%d draws by the creation roll 0x80032A40) ; content word +0x3C = %d (item %#x), +0x40 = %d ; Beannoid slot %#x bomb slot %#x' % (
        rng_before_bean, rng_after_bean, draws(rng_before_bean, rng_after_bean), m.peeks(t + 0x3C), m.peeks(t + 0x3C), m.peeks(t + 0x40), t, b))
    pad = W.Pad()
    known = live_slots(m)
    prev = None
    ev = dict(K=None, contact=None, d1=None, snd={}, fx={}, fx2={}, anim={}, hp_hist=[], newobj=[], status4=None, gone=None, recoil=[], hero_hp=[], bomb_free=None, woke=None,
              content=m.peeks(t + 0x3C), draws_at_creation=draws(rng_before_bean, rng_after_bean),
              bean_pos0=(m.peeks(t + 0x114) / 65536, m.peeks(t + 0x118) / 65536, m.peeks(t + 0x11C) / 65536), bomb_pos0=(m.peeks(b + 0x114) / 65536, m.peeks(b + 0x118) / 65536, m.peeks(b + 0x11C) / 65536))
    hero_hp0 = m.peeks(HERO + 0x14)
    last_alive = 0
    for k in range(1, nticks + 1):
        m.tick_no = k
        j0 = len(m.journal)
        rng0 = m.peek(RNG)
        W.tick(m, pad, 0, check_pad=False)
        rng1 = m.peek(RNG)
        if after_tick:
            after_tick(m, k)
        if anim is not None and k == 2:
            m.poke(t + 0x88, anim)
        snd, fx, fx2 = snd_fx(m, j0)
        s = dict(st=m.peeks(t + 0x10), hp=m.peeks(t + 0x14), ta=m.peeks(t + 0x88), ca=m.peeks(t + 0x90), fl=m.peek(t + 0x6C), dying=m.peek(t + 0x274) >> 24 & 0xFF,
                 prot=m.peeks(t + 0x1D0), touch=m.peek(t + 0x224), hitc=m.peeks(t + 0x220), x=m.peeks(t + 0x114) / 65536, y=m.peeks(t + 0x118) / 65536, z=m.peeks(t + 0x11C) / 65536,
                 bst=m.peeks(b + 0x10), bta=m.peeks(b + 0x88), hhp=m.peeks(HERO + 0x14), hst=m.peeks(HERO + 0x10), hta=m.peeks(HERO + 0x88), hx=m.peeks(HERO + 0x114) / 65536, hy=m.peeks(HERO + 0x118) / 65536)
        if ev['K'] is None and s['bst'] == 3:
            ev['K'] = k
            ev['bomb_at_K'] = (round(m.peeks(b + 0x114) / 65536, 4), round(m.peeks(b + 0x118) / 65536, 4), round(m.peeks(b + 0x11C) / 65536, 4))
            ev['bean_at_K'] = (round(s['x'], 4), round(s['y'], 4), round(s['z'], 4))
        K = ev['K']
        rel = (k - K) if K is not None else None
        new = []
        for i in range(1, 64):
            e = W.ent(i)
            if e in (b, t):
                continue
            if (m.peeks(e + 0x10) or m.peek(e + 0x68)) and i not in known:
                known.add(i)
                new.append('slot%d%s' % (i, describe(m, e)))
                ev['newobj'].append((k, rel, i, m.peeks(e + 0x68), m.peeks(e + 0x10), m.peeks(e + 0x274), round(m.peeks(e + 0x114) / 65536, 2), round(m.peeks(e + 0x118) / 65536, 2), round(m.peeks(e + 0x11C) / 65536, 2)))
        if ev['contact'] is None and s['touch'] != 0:
            ev['contact'] = k
        if ev['d1'] is None and (s['ta'] == 5 or s['hp'] != 9):
            ev['d1'] = k
        for sn in snd:
            ev['snd'].setdefault(sn, []).append((k, rel))
        for f in fx:
            ev['fx'].setdefault(f[0], []).append((k, rel, f))
        for f in fx2:
            ev['fx2'].setdefault(f[0], []).append((k, rel, f))
        if prev is None or s['ta'] != prev['ta']:
            ev['anim'][k] = (rel, s['ta'])
        if ev['woke'] is None and s['ta'] in (4, 0, 1, 3) and s['touch'] == 0 and s['hp'] == 9 and prev is not None and prev['ta'] == 2:
            ev['woke'] = (k, rel, s['ta'])
        if s['hp'] != 9 and (not ev['hp_hist'] or ev['hp_hist'][-1][2] != s['hp']):
            ev['hp_hist'].append((k, rel, s['hp']))
        if s['hhp'] != hero_hp0 and not ev['hero_hp']:
            ev['hero_hp'].append((k, rel, s['hhp']))
        if ev['status4'] is None and s['st'] == 4:
            ev['status4'] = (k, rel)
        if ev['gone'] is None and s['st'] == 0 and k > 10:
            ev['gone'] = (k, rel)
        if ev['bomb_free'] is None and s['bst'] == 0 and K is not None:
            ev['bomb_free'] = (k, rel)
        if prev is not None and (s['x'], s['y']) != (prev['x'], prev['y']) and s['st'] == 2:
            ev['recoil'].append((k, rel, round(s['x'] - prev['x'], 6), round(s['y'] - prev['y'], 6), round(s['x'], 6), round(s['y'], 6), s['ta']))
        parts = []
        if prev is None or any(prev[x] != s[x] for x in ('st', 'hp', 'ta', 'ca', 'fl', 'dying', 'prot', 'touch', 'hitc', 'bst', 'bta', 'hhp', 'hst', 'hta')) or snd or fx or fx2 or new or rng0 != rng1:
            parts.append('bean st=%d hp=%d ta=%d ca=%d fl=%#x dying=%d prot=%d touch=%#x hitc=%d | bomb st=%d ta=%d | hero hp=%d st=%d ta=%d' % (
                s['st'], s['hp'], s['ta'], s['ca'], s['fl'], s['dying'], s['prot'], s['touch'], s['hitc'], s['bst'], s['bta'], s['hhp'], s['hst'], s['hta']))
        if prev is not None and (s['x'], s['y'], s['z']) != (prev['x'], prev['y'], prev['z']):
            parts.append('bean pos=(%.2f, %.2f, %.2f) d=(%+.2f, %+.2f)' % (s['x'], s['y'], s['z'], s['x'] - prev['x'], s['y'] - prev['y']))
        if prev is not None and (s['hx'], s['hy']) != (prev['hx'], prev['hy']):
            parts.append('hero pos=(%.2f, %.2f)' % (s['hx'], s['hy']))
        if rng0 != rng1:
            parts.append('rng %08X -> %08X (%d draws)' % (rng0, rng1, draws(rng0, rng1)))
        if snd:
            parts.append('snd=%s' % snd)
        if fx:
            parts.append('fx(3BDD8)=%s' % fx)
        if fx2:
            parts.append('fx(3BE74)=%s' % fx2)
        if new:
            parts.append('NEW ' + ' '.join(new))
        if parts and not quiet:
            out('t%03d K%s %s' % (k, ('%+d' % rel) if rel is not None else '--', ' | '.join(parts)))
        prev = s
        if pf:
            m.poke(RNG, step(m.peek(RNG)))
        if seed_death is not None and K is not None and k == K + 30:
            m.poke(RNG, seed_death)
        if s['st'] != 0:
            last_alive = k
        if k > 30 and s['st'] == 0 and not new and k > last_alive + 15:
            break
    ev['hero_hp_end'] = m.peeks(HERO + 0x14)
    ev['final_bean'] = (prev['st'], prev['hp'])
    return ev


def summarize(ev, out=print):
    K = ev['K']

    def KR(k, rel):
        return ('K%+d' % rel) if rel is not None else ('t%d' % k)

    def r(k):
        return 'K%+d (t%d)' % (k - K, k) if k is not None else 'never'
    out('RESULT K (status 3 of the bomb) = t%s' % K)
    out('RESULT first contact (+0x224 of the Beannoid non-zero) = %s' % r(ev['contact']))
    out('RESULT D1 (animation 5 / life change) = %s ; life history %s' % (r(ev['d1']), [(('K%+d' % rel), hp) for (k, rel, hp) in ev['hp_hist']]))
    out('RESULT animations (target animation +0x88 transitions) = %s' % [(('K%+d' % v[0]) if v[0] is not None else 't%d' % k, v[1]) for k, v in sorted(ev['anim'].items())])
    for sn in sorted(ev['snd']):
        out('RESULT sound %d at %s' % (sn, ['%s (t%d)' % (KR(k, rel), k) for k, rel in ev['snd'][sn]]))
    for fxid in sorted(ev['fx']):
        out('RESULT effect %d (3BDD8) at %s' % (fxid, [(KR(k, rel), f[1:]) for k, rel, f in ev['fx'][fxid]]))
    for fxid in sorted(ev['fx2']):
        out('RESULT effect %d (3BE74 break effect) at %s' % (fxid, [(KR(k, rel), f[1:]) for k, rel, f in ev['fx2'][fxid]]))
    out('RESULT status 4 of the Beannoid = %s ; slot free (status 0) = %s ; bomb slot free = %s' % (r(ev['status4'][0]) if ev['status4'] else 'never', r(ev['gone'][0]) if ev['gone'] else 'never', r(ev['bomb_free'][0]) if ev['bomb_free'] else 'never'))
    out('RESULT at K: bomb (x, y, z) = %s ; Beannoid (x, y, z) = %s' % (ev.get('bomb_at_K'), ev.get('bean_at_K')))
    out('RESULT content word drawn at the creation (+0x3C) = %d ; draws at the creation = %d' % (ev['content'], ev['draws_at_creation']))
    out('RESULT objects born (t, K+, slot, type, status, kind +0x274, x, y, z) = %s' % ev['newobj'])
    out('RESULT recoil per tick, Beannoid status 2 only (t, K+, dx, dy, x, y, target animation):')
    for row in ev['recoil']:
        out('RESULT   recoil t%d %s d=(%+.6f, %+.6f) pos=(%.6f, %.6f) anim %d' % (row[0], KR(row[0], row[1]), row[2], row[3], row[4], row[5], row[6]))
    out('RESULT recoil total = (%+.4f, %+.4f) from (%.2f, %.2f, %.2f) to (%.4f, %.4f)' % (sum(x[2] for x in ev['recoil']), sum(x[3] for x in ev['recoil']), ev['bean_pos0'][0], ev['bean_pos0'][1], ev['bean_pos0'][2], ev['bean_pos0'][0] + sum(x[2] for x in ev['recoil']), ev['bean_pos0'][1] + sum(x[3] for x in ev['recoil'])))
    out('RESULT the Beannoid woke before the contact (target animation 0/1/3/4 right after 2 with no touch): %s' % (ev['woke'],))
    out('RESULT hero hp: first change %s ; at the end %d' % (ev['hero_hp'], ev['hero_hp_end']))
    rel = lambda t: ('K%+d' % (t - K)) if t is not None else '-'
    out('ONELINE bombz %s contact %s d1 %s life %s anim %s snd %s fx %s st4 %s free %s obj %s herohp %d woke %s' % (
        ev.get('bomb_at_K', (0, 0, 0))[2], rel(ev['contact']), rel(ev['d1']), [h[2] for h in ev['hp_hist']], [(('K%+d' % v[0]) if v[0] is not None else 't0', v[1]) for k, v in sorted(ev['anim'].items())][1:],
        {sn: [KR(kk, rl) for kk, rl in v] for sn, v in sorted(ev['snd'].items()) if sn != 46}, {i: [KR(kk, rl) for kk, rl, f in v] for i, v in sorted(ev['fx'].items())}, rel(ev['status4'][0]) if ev['status4'] else '-', rel(ev['gone'][0]) if ev['gone'] else '-',
        [(o[1], o[3], o[6], o[7], o[8]) for o in ev['newobj']], ev['hero_hp_end'], ev['woke']))


if __name__ == '__main__':
    hero = arg('--hero', 2)
    bean = arg('--bean', 2)
    bomb = arg('--bomb', 2)
    anim = arg('--anim', 1)
    seed = arg('--seed', 1)
    sd = arg('--seed-death', 1)
    nt = arg('--ticks', 1)
    sb = arg('--seed-before-bean', 1)
    bz = arg('--bean-z', 1)
    pz = arg('--bomb-z', 1)
    ev = run(hero, bean, bomb, bean_z=bz[0] if bz else None, bomb_z=pz[0] if pz else None, anim=anim[0] if anim else None, nticks=nt[0] if nt else 90,
             seed=seed[0] if seed else 0x12345678, seed_death=sd[0] if sd else None, seed_before_bean=sb[0] if sb else None, pf='--nopf' not in sys.argv, quiet='--quiet' in sys.argv)
    summarize(ev)
