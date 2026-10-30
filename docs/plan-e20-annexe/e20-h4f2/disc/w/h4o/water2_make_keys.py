"""water2_make_keys.py - h4f2 discovery (read-only): writes the REMADE water-2 world keys (item 0x2E: the six orbs of the table 0x8002357C, the full heal 0x80033274, the sound 0x30), with the slot index written
(R-EL-1), the per-frame generator step (_pf, R-EL-2), bench R-EL-4, as slim JSON, one file per scenario, plus a manifest (MD5 of every file).  Two runs give the same manifest.  Run from a COPY (python -B).
Derived from water1_make_keys.py (h4f1): same bench (water1_lib.run with item=0x2E), same column set, same variant patches (query corrected = Q-H4B-2/3 INFERENCE ; release once = Q-H4F1-1 INFERENCE).
usage: python -B water2_make_keys.py OUTDIR [--jobs N] [--only NAME ...]
Keys are BINARY mode unless the name says _qfix / _circfix.  Hero Hp/HpMax poked to (4, 12) in the base scenarios so that the heal of the phase 1 is visible."""
import hashlib
import json
import multiprocessing as mp
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import water1_lib as L
import world as W

ITEM = 0x2E
DECOY = (1100, 900)
HP = (4, 12)
RIGHT, DOWN, UP, LEFT, CIRCLE, CROSS = W.RIGHT, W.DOWN, W.UP, W.LEFT, W.CIRCLE, W.CROSS


def patch_query_corrected(m):
    """INFERENCE variant: 0x8003AF98 slt v0,t3,v1 -> slt v0,$zero,v1 (scan when count >= 1), 0x8003AFA8 move t6,v1 -> addiu t6,v1,1 (bound count inclusive), 0x8003B0B4 slti v0,s0,3 -> slti v0,s0,2 (sort from 2)"""
    assert m.peek(0x8003AF98) == 0x0163102A and m.peek(0x8003AFA8) == 0x00607021 and m.peek(0x8003B0B4) == 0x2A020003
    m.poke(0x8003AF98, 0x0003102A)
    m.poke(0x8003AFA8, 0x246E0001)
    m.poke(0x8003B0B4, 0x2A020002)


def patch_release_once(m):
    """INFERENCE variant (the author's rule on the proven defects): the release of C75 leaves the duration at 0, so a Circle held at the next tick (no decrement) releases AGAIN every tick; here the release also writes -1
    in +0x290 (a hook before the last store of the release, 0x8007BFF4), so the next ticks are flights whatever the Circle does.  Every other instruction is the REAL code."""
    orig = m.exec1

    def exec1(pc, w):
        if pc == 0x8007BFF4:
            m.ww(m.r[17] + 0x290, 0xFFFFFFFF)
        return orig(pc, w)
    m.exec1 = exec1


def hold(spans):
    """pad-hold function: the Circle at the tick 1 (the cast), then spans = [(t0, t1, bits)] (t0..t1 inclusive)"""
    def f(t):
        v = CIRCLE if t == 1 else 0
        for a, b, bits in spans:
            if a <= t <= b:
                v |= bits
        return v
    return f


def lock_hook(T):
    """the locked branch / default of the states without handler: the general cancel 0x800350C0 called at the head of tick T (INFERENCE on the site, the cancel code is real: critic of h4f1)"""
    def hook(m, t):
        if t == T:
            m.tick_no = t
            m.call(0x800350C0)
    return hook


def scenarios():
    SC = []
    B = dict(ticks=460, herohp=HP, item=ITEM)

    def add(name, **kw):
        d = dict(B)
        d.update(kw)
        SC.append(('water2_' + name + '_pf', d))

    # ---- base
    add('cast')
    add('cast_seedB', seed=0xA5A5A5A5)
    add('cast_hpfull', herohp=(12, 12))
    add('cast_hpover', herohp=(13, 12))
    add('cast_hpcap', herohp=(11, 12))
    add('cast_hpbig', herohp=(1, 40))
    add('cast_pm1', mp=1)
    # ---- targets: touch during the orbit, aimed drop (near), random drop (far), several, two release moments (tick 352 and tick 392)
    add('tgt_orbit_touch', targets=[(128, 100)])
    add('tgt_orbit_touch_south', targets=[(100, 124)])
    add('tgt_orbit_touch_far', targets=[(150, 100)])
    add('tgt_drop_near', targets=[(200, 100)])
    add('tgt_drop_near_hp50', targets=[(200, 100)], hp=50)
    add('tgt_drop_far', targets=[(330, 100)])
    add('tgt_drop_edge119', targets=[(219, 100)])
    add('tgt_drop_edge121', targets=[(221, 100)])
    add('tgt_three', targets=[(200, 100), (100, 200), (40, 100)])
    add('tgt_two_wrong_order', targets=[(240, 100), (190, 100)])
    add('tgt_two_wrong_order_qfix', targets=[(240, 100), (190, 100)], patch=patch_query_corrected)
    add('tgt_topslot', targets=[DECOY] * 11 + [(200, 100)], remove={1: list(range(11))})
    add('tgt_topslot_qfix', targets=[DECOY] * 11 + [(200, 100)], remove={1: list(range(11))}, patch=patch_query_corrected)
    add('tgt_vanish_before_release1', targets=[(200, 100)], remove={351: [0]})
    add('tgt_vanish_before_release2', targets=[(200, 100)], remove={391: [0]})
    add('tgt_drop_near_qfix', targets=[(200, 100)], patch=patch_query_corrected)
    add('tgt_three_qfix', targets=[(200, 100), (100, 200), (40, 100)], patch=patch_query_corrected)
    # ---- the hero walks / jumps after the pose (free from the tick ~229)
    add('walk_east', hold_fn=hold([(235, 310, RIGHT)]))
    add('walk_south_west', hold_fn=hold([(235, 275, DOWN | LEFT)]))
    add('walk_north_into_wall', hold_fn=hold([(235, 320, UP)]), cells=L.cells_cols(0, 51, (0, 0, 0x40, 0), 4, 4))
    add('walk_west_to_edge', hero=(60, 100), hold_fn=hold([(235, 330, LEFT)]))
    add('jump240', hold_fn=hold([(240, 242, CROSS)]))
    # ---- the Circle held
    add('circle_tap_200', hold_fn=hold([(200, 204, CIRCLE)]))
    add('circle_hold_330_360', ticks=520, hold_fn=hold([(330, 360, CIRCLE)]))
    add('circle_hold_352_356', hold_fn=hold([(352, 356, CIRCLE)]))
    add('circle_hold_353_360', hold_fn=hold([(353, 360, CIRCLE)]))
    add('circle_hold_353_360_circfix', hold_fn=hold([(353, 360, CIRCLE)]), patch=patch_release_once)
    add('circle_hold_392_396', hold_fn=hold([(392, 396, CIRCLE)]))
    add('circle_hold_393_400', hold_fn=hold([(393, 400, CIRCLE)]))
    add('circle_hold_393_400_circfix', hold_fn=hold([(393, 400, CIRCLE)]), patch=patch_release_once)
    # ---- interruptions (R-EL-6): the hero animation poked to 0x31 before the tick T
    for T in (10, 33, 34, 41, 42, 43, 62, 82, 83, 101, 102, 103, 122, 142, 143, 172, 173, 202, 203, 300, 352, 353, 392, 393):
        SC.append(('water2_hurt%d_pf' % T, dict(ticks=T + 75, herohp=HP, hurt=T, item=ITEM)))
    # ---- the locked branch / states without handler: the general cancel at the head of the tick T
    for T in (200, 250, 352, 360):
        add('lock%d' % T, ticks=T + 30, hook=lock_hook(T))
    add('lock100_one_free', ticks=130, targets=[DECOY] * 62, hook=lock_hook(100))
    # ---- edges
    add('edge_west_x20', hero=(20, 100))
    add('edge_west_x50', hero=(50, 100))
    add('edge_west_x60', hero=(60, 100))
    add('edge_north_y10', hero=(100, 10))
    add('edge_north_y40', hero=(100, 40))
    add('edge_east_x1235', hero=(1235, 100))
    add('edge_south_y950', hero=(100, 950))
    # ---- the table of slots
    add('table_full', ticks=260, targets=[DECOY] * 63)
    for free in (1, 2, 3, 4, 5, 6):
        add('table_%d_free' % free, targets=[DECOY] * (63 - free))
    # ---- terrain
    add('wall_col5', cells=L.cells_cols(5, 5, (0, 0, 0x40, 0)))
    add('wall_col3', cells=L.cells_cols(3, 3, (0, 0, 0x40, 0)))
    add('step_hb1_col5_9', cells=L.cells_cols(5, 9, (1, 0, 0, 0)))
    add('water_cols5_12', cells=L.cells_cols(5, 12, (0, 0, 0, 0x08)))
    add('hero_in_water_cols3_5', ticks=260, cells=L.cells_cols(3, 5, (0, 0, 0, 0x08)))
    return SC


ENT_KEEP = ('status', 'id', 'type', 'flags', 'x', 'y', 'z', 'fx', 'fy', 'fz', 'anim_t', 'anim_c', 'dir_t', 'dir_c', 'row', 'animend', 'b274', 'b278_slot', 'b27c', 'w280', 'w284', 'w288', 'w28c', 'w290', 'cc', 'd0', 'dc', 'e0',
            'c20', 'c1cc', 'c1d0', 'touch', 'slope', 'adj13c', 'ground', 'hb', 'atk_attr', 'atk_pow')
TGT_KEEP = ('status', 'id', 'type', 'x', 'y', 'z', 'hp', 'c1cc', 'c1d0', 'touch')


def slim(res, name, meta, out):
    rows = []
    for r in res['rows']:
        ents = {}
        for i, e in r['ents'].items():
            if i == 0:
                continue
            keep = ENT_KEEP if e['type'] == 19 else TGT_KEEP
            ents[str(i)] = {k: e[k] for k in keep}
        h = r['ents'].get(0, {})
        evs = []
        for n, a in r['journal']:
            if n == 'sound' and a == 0:
                continue                                  # snd(0) is the animation sound of sfx 0: noise (c1_make_keys.py drops it too)
            evs.append(L.jfmt(n, a))
        rows.append(dict(t=r['t'], hero=dict(anim_t=r['hero_anim_t'], anim_c=r['hero_anim_c'], x=h.get('x'), y=h.get('y'), z=h.get('z'), fx=h.get('fx'), fy=h.get('fy'), hp=h.get('hp')),
                         item=dict(inuse=r['inuse'], phase=r['phase'], counter=r['counter'], heal=r['heal'], mp=r['mp']), count=r['count'],
                         rng0=r['rng0'], rng1=r['rng1'], rng2=r['rng2'], draws=r['draws'], ents=ents, hits=r['hits'], resolved=r['resolved'], events=evs))
    path = os.path.join(out, name + '.json')
    json.dump(dict(scenario=name, meta=meta, target_slots=res['targets'], rows=rows), open(path, 'w'), sort_keys=True, separators=(',', ':'), default=str)
    return path


def work(args):
    idx, out = args
    name, kw = scenarios()[idx]
    kw = dict(kw)
    res = L.run(**kw)
    p = kw.get('patch')
    meta = dict(item=kw.get('item'), ticks=kw.get('ticks'), seed=kw.get('seed', 0x12345678), hurt=kw.get('hurt'), targets=kw.get('targets', []), remove={str(k): v for k, v in (kw.get('remove') or {}).items()},
                cells=('custom' if kw.get('cells') else 'flat'), hero=kw.get('hero', (100, 100)), herohp=kw.get('herohp'), mp=kw.get('mp', 4), hold=('pad' if kw.get('hold_fn') else 'circle-at-tick-1'),
                lock=('general cancel at the head of the tick (INFERENCE on the site)' if kw.get('hook') else None),
                patch=((p.__name__) if p else None), pf=True, faithful_slot_index=True, uninit_reads=len(res['uninit']))
    path = slim(res, name, meta, out)
    h = hashlib.md5(open(path, 'rb').read()).hexdigest()
    return name, h, len(res['uninit'])


def main():
    out = sys.argv[1]
    only = None
    if '--only' in sys.argv:
        only = set(sys.argv[sys.argv.index('--only') + 1:])
    jobs = int(sys.argv[sys.argv.index('--jobs') + 1]) if '--jobs' in sys.argv else 1
    os.makedirs(out, exist_ok=True)
    sc = scenarios()
    todo = [(i, out) for i, (n, _) in enumerate(sc) if not only or n in only]
    if jobs > 1:
        with mp.Pool(jobs) as pool:
            res = pool.map(work, todo, chunksize=1)
    else:
        res = [work(a) for a in todo]
    man = []
    for name, h, un in res:
        man.append('%s  %s.json' % (h, name))
        print(name, 'ok', h, 'uninit', un, flush=True)
    open(os.path.join(out, 'manifest.txt' if not only else 'manifest_only.txt'), 'w').write('\n'.join(man) + '\n')


if __name__ == '__main__':
    main()
