"""wind2_make_keys.py - h4e2 discovery (read-only): writes the REMADE wind-2 world keys (slot index written, +0x48 = -1, per-frame generator step _pf, bench R-EL-4) as slim JSON, one file per scenario, plus a manifest.txt (MD5 of every
file).  Two runs give the same manifest.  Run from a COPY (python -B).
usage: python -B wind2_make_keys.py OUTDIR [--only NAME ...]

Naming (the settings of TargetQuery on the DLL side, as e20-h4e1):
  wind2_<scn>_pf            no target (or a scenario where the query never has two results nor a bound problem): InclusiveBound and SortThreshold indifferent
  wind2_<scn>_dec_pf        the binary query (bound exclusive, sort from 3 results) -> DLL InclusiveBound true (the caller, the tornado, is born AFTER every target: it holds the highest slot, so the bound hides nothing), SortThreshold 3
  wind2_<scn>_fix_pf        the corrected query (count word raised by one during the call = inclusive bound, 0x8003B0B4 patched to sort from 2 results) -> the PRODUCTION defaults (InclusiveBound true, SortThreshold 2)
  wind2_<scn>_bin_pf        the binary query where the bound can hide a target (topslot): not comparable without h4b1b
"""
import hashlib
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import wind2_lib as L

OUT = sys.argv[1]
ONLY = None
if '--only' in sys.argv:
    ONLY = set(sys.argv[sys.argv.index('--only') + 1:])
os.makedirs(OUT, exist_ok=True)

TOR_KEEP = ('status', 'id', 'type', 'flags', 'x', 'y', 'z', 'fx', 'fy', 'fz', 'anim_t', 'anim_c', 'dir_t', 'dir_c', 'row', 'animend', 'b274', 'b278', 'b27c', 'c20', 'c1cc', 'c1d0', 'touch', 'slope',
            'adj13c', 'ground', 'hb', 'atk_attr', 'atk_pow', 'adjx', 'adjy', 'finx', 'finy', 'finz')
TGT_KEEP = ('status', 'id', 'type', 'flags', 'x', 'y', 'z', 'hp', 'fx', 'fy', 'adjx', 'adjy', 'finx', 'finy', 'adj13c', 'ground', 'c20', 'c1cc', 'c1d0', 'touch')


def slim(res, name, meta):
    rows = []
    for r in res['rows']:
        ents = {}
        for i, e in r['ents'].items():
            if i == 0:
                continue
            keep = TOR_KEEP if e['type'] == 24 else TGT_KEEP
            ents[str(i)] = {k: e[k] for k in keep}
        h = r['ents'].get(0, {})
        evs = []
        for n, a in r['journal']:
            if n == 'sound' and a == 0:
                continue                                  # snd(0) is the animation sound of sfx 0: noise (the keys of h4d2 drop it too)
            evs.append(L.jfmt(n, a))
        rows.append(dict(t=r['t'], hero=dict(anim_t=r['hero_anim_t'], anim_c=r['hero_anim_c'], x=h.get('x'), y=h.get('y'), z=h.get('z'), hp=h.get('hp')),
                         item=dict(inuse=r['inuse'], phase=r['phase'], counter=r['counter'], mp=r['mp']), ptr_slot=r['ptr_slot'], ident=r['ident'], count=r['count'],
                         rng0=r['rng0'], rng1=r['rng1'], rng2=r['rng2'], draws=r['draws'], ents=ents, hits=r['hits'], resolved=r['resolved'], events=evs,
                         push={str(k): v for k, v in r['push'].items()}, queries=r['queries'], dirs=r['dirs'], fxforce=r['fxforce']))
    path = os.path.join(OUT, name + '.json')
    json.dump(dict(scenario=name, meta=meta, target_slots=res['targets'], decoy_slot=res['decoy'], rows=rows), open(path, 'w'), sort_keys=True, separators=(',', ':'), default=str)
    return path


SC = []
TICKS = 262                           # past the release of the object at 242 (R-EL-1: 242), the last tornado entity gone at 215


def add(name, **kw):
    kw.setdefault('ticks', TICKS)
    SC.append((name, kw))


def add_q(base, **kw):
    """the dec and the fix variants of a scenario with targets"""
    add('wind2_%s_dec_pf' % base, query='dec', **kw)
    add('wind2_%s_fix_pf' % base, query='fix', **kw)


# ---- the life of the cast, no target -------------------------------------------------------------------------------------------------------------------------------------------
add('wind2_cast_pf')
add('wind2_cast_pf_seedB', seed=0xA5A5A5A5)
add('wind2_cast_pf_south', hero_dir=0)
# ---- R-EL-6: the hero animation poked to 0x31 right before the tick T (the guard cancels at T; in the phase 2, with no guard, the object is freed at T) -----------------------------------
for T in (10, 33, 34, 35, 36, 100, 190, 212, 213, 214, 215, 216, 230):
    add('wind2_hurt%d_pf' % T, ticks=T + 70, hurt=T)
# ---- the table of slots -------------------------------------------------------------------------------------------------------------------------------------------------------
FULL = [(500 + (i % 10) * 10, 300 + (i // 10) * 10) for i in range(63)]
add('wind2_full_table_pf', ticks=80, extra_blocks=FULL)
add('wind2_one_free_slot_pf', ticks=262, extra_blocks=FULL[:62])
# ---- targets ---------------------------------------------------------------------------------------------------------------------------------------------------------------
NEAR = (140, 100)                     # dx 40: inside the box of the tornado (60 x 40 around it, plus the half body of the block): hit at the birth tick, never pulled
FAR = (160, 100)                      # dx 60: outside the box, pulled until it enters it
add_q('in_box', targets=[NEAR])
add_q('one_far', targets=[FAR])
add_q('one_far_south', targets=[(100, 170)])
add_q('three', targets=[(180, 100), (100, 150), (40, 100)])
RING8 = [(100 + dx, 100 + dy) for (dx, dy) in ((70, 0), (60, 60), (0, 80), (-65, 65), (-90, 0), (-70, -70), (0, -100), (75, -75))]
add_q('ring8', targets=RING8)
TIES = [(100 + dx, 100 + dy) for (dx, dy) in ((60, 0), (0, 60), (-60, 0), (0, -60), (90, 0), (0, 90), (-90, 0), (0, -90))]
add_q('ring8_ties', targets=TIES)
add_q('two_wrong_order', targets=[(260, 100), (180, 100)])
add_q('tie2', targets=[(180, 100), (20, 100)])
# the window of the handler: |dx| <= 320 px and |dy| <= 240 px, the hero at (100, 100); a block at the edge, at the edge + 1 px
add_q('dx320', targets=[(420, 100)])
add_q('dx321', targets=[(421, 100)])
add_q('dy240', targets=[(100, 340)])
add_q('dy241', targets=[(100, 341)])
# a first candidate out of the window does not stop the search (unlike the wind 1): A is the nearest (260 px) but |dy| > 240, B is farther (300 px) and inside
add_q('skip_then_pick', targets=[(100, 360), (400, 100)])
add_q('skip_then_pick_rev', targets=[(400, 100), (100, 360)])
# not class A: never a candidate, never hit
add('wind2_not_class_a_pf', targets=[dict(x=160, y=100, flags_or=0)])
add('wind2_not_class_a_plus_class_a_pf', targets=[dict(x=160, y=100, flags_or=0), dict(x=100, y=170)])
# the highest slot: 11 decoys in the slots 1..11 are destroyed at the head of the tick 1, the target takes the slot 12; the tornado is born in the slot 1 (lowest free)
DEC = (1100, 900)
add('wind2_topslot_bin_pf', targets=[DEC] * 11 + [(160, 100)], remove={1: list(range(11))}, query='bin')
add('wind2_topslot_fix_pf', targets=[DEC] * 11 + [(160, 100)], remove={1: list(range(11))}, query='fix')
add('wind2_topslot_qfix_pf', targets=[DEC] * 11 + [(160, 100)], remove={1: list(range(11))}, query='qfix')
# a target destroyed while it is pulled, and the hit counter
add_q('vanish60', targets=[(200, 100)], remove={60: [0]})
# the target the push moves into the box and the box it leaves: a target that walks away is not simulated; the hit cadence is read on in_box (hit at the birth tick, then every 25 ticks, never pulled)
# ---- terrain: a wall on the way (a block that stops dead: NoObstacleSlide 0x2000), the same target made enemy-like (gravity, slide) ------------------------------------------------------------------
WALL5 = L.cells_cols(5, 5, (0, 0, 0x40, 0))
add_q('wall_col5_block', targets=[FAR], cells=WALL5)
add_q('wall_col5_enemylike', targets=[dict(x=160, y=100, set=0x100, clear=0x2000)], cells=WALL5)
# the map edge: the hero at the west edge, a block on its west side
# (the push moves a block toward the tornado and swirls it clockwise: the block south of the tornado goes west, the one west of it goes north, the one north of it goes east, the one east of it goes south)
add_q('edge_west', targets=[dict(x=30, y=150)], hero=(30, 100))
add_q('edge_north', targets=[dict(x=40, y=30)], hero=(100, 30))
add_q('edge_east', targets=[dict(x=1230, y=40)], hero=(1230, 100))
add_q('edge_south', targets=[dict(x=160, y=940)], hero=(100, 940))
# a step up (a raised block of cells between the target and the tornado): height byte 1 = 16 px
add_q('step_col5', targets=[FAR], cells=L.cells_cols(5, 5, (1, 0, 0, 0)))
# water under the target
add_q('water_cols6_8', targets=[FAR], cells=L.cells_cols(6, 8, (0, 0, 0, 0x08)))

man = []
for name, kw in SC:
    if ONLY and name not in ONLY:
        continue
    kw = dict(kw)
    res = L.run(**kw)
    meta = dict(ticks=kw.get('ticks'), seed=kw.get('seed', 0x12345678), hurt=kw.get('hurt'), query=kw.get('query', 'bin'),
                targets=[(t if not isinstance(t, dict) else {k: v for k, v in t.items()}) for t in kw.get('targets', [])], hero=list(kw.get('hero', (100, 100))), hero_dir=kw.get('hero_dir', 24),
                remove={str(k): v for k, v in (kw.get('remove') or {}).items()}, cells=('custom' if kw.get('cells') else 'flat'), extra_blocks=len(kw.get('extra_blocks', ())),
                pf=True, faithful_slot_index=True, uninit_reads=len(res['uninit']))
    path = slim(res, name, meta)
    h = hashlib.md5(open(path, 'rb').read()).hexdigest()
    man.append('%s  %s' % (h, os.path.basename(path)))
    print(name, 'ok', h, 'uninit', len(res['uninit']), flush=True)
if not ONLY:
    open(os.path.join(OUT, 'manifest.txt'), 'w').write('\n'.join(sorted(man, key=lambda s: s.split('  ')[1])) + '\n')
