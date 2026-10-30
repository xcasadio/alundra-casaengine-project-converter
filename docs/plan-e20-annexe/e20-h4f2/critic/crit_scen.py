"""Critic's extra water-2 scenarios (copy of the bench, python -B). usage: python -B crit_scen.py OUTDIR [--jobs N]"""
import hashlib, json, multiprocessing as mp, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import water2_make_keys as K
import water1_lib as L
import world as W
ITEM = 0x2E
HP = (4, 12)
CIRCLE = W.CIRCLE

def sc():
    S = []
    B = dict(ticks=470, herohp=HP, item=ITEM)
    def add(name, **kw):
        d = dict(B); d.update(kw); S.append(('crit2_' + name + '_pf', d))
    # re-cast at 394 (the object is free at 393, the second group flies until 432): the new press starts a NEW tome
    add('recast394', hold_fn=K.hold([(394, 395, CIRCLE)]))
    # ... and an interruption (the guard poke) at 400 cancels the NEW cast and sweeps the OLD cast's flying orbs
    add('recast394_hurt400', hold_fn=K.hold([(394, 395, CIRCLE)]), hurt=400)
    add('recast394_lock400', hold_fn=K.hold([(394, 395, CIRCLE)]), hook=K.lock_hook(400))
    # general cancel at the head of the release tick of the second group (the first group lands at this tick)
    add('lock392', ticks=420, hook=K.lock_hook(392))
    add('lock380', ticks=420, hook=K.lock_hook(380))
    # the Circle held from the cast to tick 300: the orbs never count down
    add('hold_1_300', ticks=520, hold_fn=K.hold([(1, 300, CIRCLE)]))
    add('hold_1_300_circfix', ticks=520, hold_fn=K.hold([(1, 300, CIRCLE)]), patch=K.patch_release_once)
    # a hold that starts after the first release and runs through the landing of the first group, binary and corrected
    add('hold_375_400', hold_fn=K.hold([(375, 400, CIRCLE)]))
    add('hold_375_400_circfix', hold_fn=K.hold([(375, 400, CIRCLE)]), patch=K.patch_release_once)
    # hold from 433 (all orbs gone, object free): a plain new cast, to see the bench keeps its calendar
    add('recast_late', ticks=520, hold_fn=K.hold([(440, 441, CIRCLE)]))
    # the heal on a hero at 1 PV of 1 (the alarm is off at 1/1?) and at the cap
    add('cast_hp1of1', herohp=(1, 1))
    add('cast_hp0of12', herohp=(0, 12))
    return S

def work(a):
    i, out = a
    name, kw = sc()[i]
    res = L.run(**dict(kw))
    meta = dict(item=kw.get('item'), ticks=kw.get('ticks'), seed=kw.get('seed', 0x12345678), hurt=kw.get('hurt'), targets=kw.get('targets', []), remove={}, cells='flat', hero=kw.get('hero', (100, 100)),
                herohp=kw.get('herohp'), mp=kw.get('mp', 4), hold='pad' if kw.get('hold_fn') else 'circle-at-tick-1', lock='cancel@head' if kw.get('hook') else None, patch=(kw['patch'].__name__ if kw.get('patch') else None),
                pf=True, faithful_slot_index=True, uninit_reads=len(res['uninit']))
    p = K.slim(res, name, meta, out)
    return name, hashlib.md5(open(p, 'rb').read()).hexdigest(), len(res['uninit'])

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    jobs = int(sys.argv[sys.argv.index('--jobs') + 1]) if '--jobs' in sys.argv else 1
    todo = [(i, out) for i in range(len(sc()))]
    with mp.Pool(jobs) as pool:
        res = pool.map(work, todo, chunksize=1)
    open(os.path.join(out, 'manifest.txt'), 'w').write('\n'.join('%s  %s.json' % (h, n) for n, h, u in res) + '\n')
    for n, h, u in res: print(n, h, 'uninit', u, flush=True)
