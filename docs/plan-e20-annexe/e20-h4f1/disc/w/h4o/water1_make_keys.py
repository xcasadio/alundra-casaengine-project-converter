"""water1_make_keys.py - h4f1 discovery (read-only): writes the REMADE water-1 world keys (slot index written, +0x48 = -1, per-frame generator step _pf, bench R-EL-4) as slim JSON, one file per scenario, plus a
manifest (MD5 of every file).  Two runs give the same manifest.  Run from a COPY (python -B).  Derived from fire1_make_keys.py (h4d2).
usage: python -B water1_make_keys.py OUTDIR [--only NAME ...]
The keys are the BINARY mode (query bound exclusive, sort from 3 results).  The _qfix keys are scenarios on the binary with three instructions of the query patched (inclusive bound, sort from 2 results): INFERENCE, what the DLL
gives under the production defaults of Q-H4B-2 and Q-H4B-3.  Hero Hp/HpMax poked to (4, 12) in the base scenarios so that the heal of the tick 30 of the phase 1 is visible."""
import hashlib
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import water1_lib as L
import world as W

OUT = sys.argv[1]
ONLY = None
if '--only' in sys.argv:
    ONLY = set(sys.argv[sys.argv.index('--only') + 1:])
os.makedirs(OUT, exist_ok=True)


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


ENT_KEEP = ('status', 'id', 'type', 'flags', 'x', 'y', 'z', 'fx', 'fy', 'fz', 'anim_t', 'anim_c', 'dir_t', 'dir_c', 'row', 'animend', 'b274', 'b278_slot', 'b27c', 'w280', 'w284', 'w288', 'w28c', 'w290', 'cc', 'd0', 'dc', 'e0',
            'c20', 'c1cc', 'c1d0', 'touch', 'slope', 'adj13c', 'ground', 'hb', 'atk_attr', 'atk_pow')
TGT_KEEP = ('status', 'id', 'type', 'x', 'y', 'z', 'hp', 'c1cc', 'c1d0', 'touch')


def slim(res, name, meta):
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
    path = os.path.join(OUT, name + '.json')
    json.dump(dict(scenario=name, meta=meta, target_slots=res['targets'], rows=rows), open(path, 'w'), sort_keys=True, separators=(',', ':'), default=str)
    return path


DECOY = (1100, 900)
HP = (4, 12)
RIGHT, DOWN, UP, LEFT, CIRCLE = W.RIGHT, W.DOWN, W.UP, W.LEFT, W.CIRCLE


def hold(spans):
    """pad-hold function: the Circle at the tick 1 (the cast), then spans = [(t0, t1, bits)] (t0..t1 inclusive)"""
    def f(t):
        v = CIRCLE if t == 1 else 0
        for a, b, bits in spans:
            if a <= t <= b:
                v |= bits
        return v
    return f


SC = []
B = dict(ticks=420, herohp=HP)
SC.append(('water1_cast_pf', dict(B)))
SC.append(('water1_cast_pf_seedB', dict(B, seed=0xA5A5A5A5)))
SC.append(('water1_cast_hpcap_pf', dict(B, herohp=(11, 12))))
SC.append(('water1_cast_hpbig_pf', dict(B, herohp=(1, 40))))
# targets: touch during the orbit, aimed drop (near), random drop (far), several
SC.append(('water1_tgt_orbit_touch_pf', dict(B, targets=[(128, 100)])))
SC.append(('water1_tgt_drop_near_pf', dict(B, targets=[(200, 100)])))
SC.append(('water1_tgt_drop_far_pf', dict(B, targets=[(330, 100)])))
SC.append(('water1_tgt_drop_edge119_pf', dict(B, targets=[(219, 100)])))
SC.append(('water1_tgt_drop_edge121_pf', dict(B, targets=[(221, 100)])))
SC.append(('water1_tgt_three_pf', dict(B, targets=[(200, 100), (100, 200), (40, 100)])))
SC.append(('water1_tgt_two_wrong_order_pf', dict(B, targets=[(240, 100), (190, 100)])))
SC.append(('water1_tgt_two_wrong_order_qfix_pf', dict(B, targets=[(240, 100), (190, 100)], patch=patch_query_corrected)))
SC.append(('water1_tgt_topslot_pf', dict(B, targets=[DECOY] * 11 + [(200, 100)], remove={1: list(range(11))})))
SC.append(('water1_tgt_topslot_qfix_pf', dict(B, targets=[DECOY] * 11 + [(200, 100)], remove={1: list(range(11))}, patch=patch_query_corrected)))
SC.append(('water1_tgt_vanish_before_release_pf', dict(B, targets=[(200, 100)], remove={341: [0]})))
SC.append(('water1_tgt_drop_near_qfix_pf', dict(B, targets=[(200, 100)], patch=patch_query_corrected)))
SC.append(('water1_tgt_three_qfix_pf', dict(B, targets=[(200, 100), (100, 200), (40, 100)], patch=patch_query_corrected)))
# the hero walks after the pose
SC.append(('water1_walk_east_pf', dict(B, hold_fn=hold([(175, 250, RIGHT)]))))
SC.append(('water1_walk_south_west_pf', dict(B, hold_fn=hold([(175, 215, DOWN | LEFT)]))))
SC.append(('water1_walk_north_into_wall_pf', dict(B, hold_fn=hold([(175, 260, UP)]), cells=L.cells_cols(0, 51, (0, 0, 0x40, 0), 4, 4))))
# the Circle held
SC.append(('water1_circle_tap_200_pf', dict(B, hold_fn=hold([(200, 204, CIRCLE)]))))
SC.append(('water1_circle_hold_330_360_pf', dict(B, ticks=460, hold_fn=hold([(330, 360, CIRCLE)]))))
SC.append(('water1_circle_hold_343_350_pf', dict(B, hold_fn=hold([(343, 350, CIRCLE)]))))
SC.append(('water1_circle_hold_342_346_pf', dict(B, hold_fn=hold([(342, 346, CIRCLE)]))))
SC.append(('water1_circle_hold_343_350_circfix_pf', dict(B, hold_fn=hold([(343, 350, CIRCLE)]), patch=patch_release_once)))
# interruptions (R-EL-6): the hero animation poked to 0x31 before the tick T
for T in (10, 33, 34, 41, 42, 43, 62, 82, 83, 112, 142, 143, 200, 300):
    SC.append(('water1_hurt%d_pf' % T, dict(ticks=T + 75, herohp=HP, hurt=T)))
# edges
SC.append(('water1_edge_west_x20_pf', dict(B, hero=(20, 100))))
SC.append(('water1_edge_north_y10_pf', dict(B, hero=(100, 10))))
SC.append(('water1_edge_east_x1235_pf', dict(B, hero=(1235, 100))))
SC.append(('water1_edge_south_y950_pf', dict(B, hero=(100, 950))))
# the table of slots
SC.append(('water1_table_full_pf', dict(ticks=200, herohp=HP, targets=[DECOY] * 63)))
SC.append(('water1_table_one_free_pf', dict(B, targets=[DECOY] * 62)))
SC.append(('water1_table_two_free_pf', dict(B, targets=[DECOY] * 61)))
# terrain
SC.append(('water1_wall_col5_pf', dict(B, cells=L.cells_cols(5, 5, (0, 0, 0x40, 0)))))
SC.append(('water1_step_hb1_col5_9_pf', dict(B, cells=L.cells_cols(5, 9, (1, 0, 0, 0)))))
SC.append(('water1_water_cols5_12_pf', dict(B, cells=L.cells_cols(5, 12, (0, 0, 0, 0x08)))))
SC.append(('water1_hero_in_water_cols3_5_pf', dict(ticks=200, herohp=HP, cells=L.cells_cols(3, 5, (0, 0, 0, 0x08)))))

man = []
for name, kw in SC:
    if ONLY and name not in ONLY:
        continue
    kw = dict(kw)
    res = L.run(**kw)
    meta = dict(ticks=kw.get('ticks'), seed=kw.get('seed', 0x12345678), hurt=kw.get('hurt'), targets=kw.get('targets', []), remove={str(k): v for k, v in (kw.get('remove') or {}).items()},
                cells=('custom' if kw.get('cells') else 'flat'), hero=kw.get('hero', (100, 100)), herohp=kw.get('herohp'), hold=('pad' if kw.get('hold_fn') else 'circle-at-tick-1'),
                patch=((kw['patch'].__doc__.split(':')[0] if kw.get('patch') and kw['patch'].__name__ == 'patch_release_once' else 'query corrected (INFERENCE)') if kw.get('patch') else None), pf=True, faithful_slot_index=True, uninit_reads=len(res['uninit']))
    path = slim(res, name, meta)
    h = hashlib.md5(open(path, 'rb').read()).hexdigest()
    man.append('%s  %s' % (h, os.path.basename(path)))
    print(name, 'ok', h, 'uninit', len(res['uninit']), flush=True)
open(os.path.join(OUT, 'manifest.txt' if not ONLY else 'manifest_only.txt'), 'w').write('\n'.join(man) + '\n')
