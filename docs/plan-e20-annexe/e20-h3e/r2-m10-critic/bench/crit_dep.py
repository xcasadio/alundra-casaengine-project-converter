"""m10_dep.py - h3e-r2-m10: ONE INTEGRATED KEY per departure on the map 10.

The hero stands at (HX, HY) facing DIR, still; pad: the direction held for the ticks 1-3, Circle at tick 4 (the bomb 0x23 is taken in the hands), Square at tick SQ (50: the throw).
The world is the integrated world of m10lib.py / m10run.py: the real MovePlayer, the real C62, the real cells, the REAL runner on the rock block (record 104, program C[75]), the REAL 0x95 / 0x8E / 0x8F / 0x8B / 0x5B /
0x5E / 0x8D / 0x59 handlers, the child born by the REAL 0x8B (record 105), the real pickup, the 22 REAL map-event programs of the map (flags 215 and 712 raised by default: the arc configuration of D-H3E-3).

usage: python -B m10_dep.py HX HY DIR [opts]
   opts: sq=N (tick of the Square, 50)  tail=N (ticks after K, 150)  events=0|1 (default 1)  flags=215,712 (default; flags= for none)  tsv=PATH (the per-tick table)  walk=T0:DIR:N (hold DIR from tick T0 for N ticks)
"""
import sys
from m10run import *

args = sys.argv[1:]
HX, HY, DIR = int(args[0]), int(args[1]), args[2]
opt = {}
walks = []
for a in args[3:]:
    k, v = a.split('=', 1)
    if k == 'walk':
        t0, d, n = v.split(':')
        walks.append((int(t0), d, int(n)))
    else:
        opt[k] = v
SQ = int(opt.get('sq', 50))
TAIL = int(opt.get('tail', 150))
EVENTS = int(opt.get('events', 1))
FLAGS = [int(x) for x in opt.get('flags', '215,712').split(',') if x]
TSV = opt.get('tsv')
PRESS = int(opt.get('press', 3))             # ticks of direction press at the start (3 in the keys; 0 = Alundra only faces the direction and does not walk)

PARENT0 = int(opt.get('parent0', 0))         # counterfactual (mutation probe): the child's ParentEntity (+0x0C) is zeroed by the harness right after its birth tick: the search code 137 finds nothing
NIBBLE = int(opt['nibble']) if 'nibble' in opt else None       # counterfactual: the nibble byte of the type index 3 (0x80098FA7, = 4, the bomb) is poked
SEED = int(opt['seed'], 0) if 'seed' in opt else None
RNGSTEP = int(opt.get('rngstep', 0))
ALLSPAWN = int(opt.get('allspawn', 0))
import functools, m10run
if ALLSPAWN:
    m10run.build = functools.partial(m10run.build, indices=(1, 2, 25, 100, 247, 254))
def _find_bomb(self):
    m = self.m
    if self.bomb is not None and m.peeks(self.bomb + 0x68) == 2:
        return self.bomb
    for i in range(1, 64):
        e = W.ent(i)
        if m.peeks(e + 0x68) == 2 and m.peeks(e + 0x10):
            self.bomb = e
            return e
    return None
def _find_child(self):
    m = self.m
    if self.child is not None:
        return self.child
    if not self.blk:
        return None
    for i in range(1, 64):
        e = W.ent(i)
        if e != self.blk and m.peeks(e + 0x10) and m.peek(e + 0x0C) == self.blk:
            self.child = e
            return e
    return None
m10run.Run.find_bomb = _find_bomb
m10run.Run.find_child = _find_child
R = Run(HX, HY, DIR, flags=FLAGS, events=bool(EVENTS), spawn_block=not ALLSPAWN)
RNGA = 0x80098708
def rstep(s):
    return (s * 0x7D2B89DD + 0xE06A02E7) & 0xFFFFFFFF
if ALLSPAWN:
    # the REAL map load loop of 0x8003B24C: for every record with a non-zero first word, call 0x8003A1B8(owner 0, record i, mode 0) in index order (window + bit 0x40 test inside)
    spawned = []
    for i, e in enumerate(R.md.entities):
        if not e:
            continue
        p = R.m.call(SPAWN_REC, 0, i, 0) & M32
        if p:
            spawned.append((i, (p - HERO) // 0x294))
        if i == 104:
            R.blk = p
    print('ALLSPAWN: records spawned (record, slot):', spawned)
    R.m.uninit_reads.clear()
if SEED is not None:
    R.m.poke(RNGA, SEED)
if NIBBLE is not None:
    R.m.poke8(0x80098FA7, NIBBLE)
p0_done = False
n23_0 = R.count(0x23)
tmax = None
for t in range(1, 3000):
    row = R.step(pad_hold(t, DIR, sq=SQ, press=PRESS, walks=walks))
    if RNGSTEP:
        R.m.poke(RNGA, rstep(R.m.peek(RNGA)))
    if PARENT0 and R.child is not None and not p0_done:
        R.m.poke(R.child + 0x0C, 0)
        p0_done = True
    if tmax is None and R.t3 is not None:
        tmax = R.t3 + TAIL
    if tmax is not None and t >= tmax:
        break
rows = R.rows
S = summarize(rows, DIR)
K = S['K']
if PARENT0 or NIBBLE is not None:
    print('COUNTERFACTUAL: parent0=%d nibble=%s' % (PARENT0, NIBBLE))
print('DEPARTURE hero (%d, %d) facing %s ; pad: %s held ticks 1-%d, Circle 4, Square %d ; walks=%s ; map events=%d ; flags=%s ; item 0x23 count at start %d' % (HX, HY, DIR, DIR, PRESS, SQ, walks, EVENTS, FLAGS, n23_0))
print('K = tick %s' % K)


def rel(t):
    return ('t%d (K%+d)' % (t, t - K)) if (t is not None and K) else 'none'


print('hero after the %d-tick press (tick 4): %s ; hero at K: %s' % (3, S['hero_after_press'], tuple('%.2f' % v for v in S['hero_at_K'])))
print('bomb born %s ; thrown %s ; rest at K: (%.2f, %.2f, z %.2f) ; status 4 at %s ; slot free at %s' % (rel(S['bomb_born']), rel(S['bomb_thrown']), S['bomb_rest'][0], S['bomb_rest'][1], S['bomb_rest'][2], rel(S['bomb_st4']), rel(S['bomb_free'])))
print('0x95 program run returned 1: %s ; 0x8E: %s ; 0x8F: %s ; 0x8B (child born): %s ; child first seen: %s' % (rel(S['p95_one']), rel(S['op8E']), rel(S['op8F']), rel(S['op8B']), rel(S['child_born'])))
print('0x5B: %s ; 0x5E: %s ; 0x8D pass (0x59 ran): %s' % (rel(S['op5B']), rel(S['op5E']), rel(S['op59'])))
print('camera sway word 0x800E4338 (written by 0x8E, cleared by 0x8F): set to 1 at %s ; cleared at %s ; parameters read (byte1, byte2, byte3, byte4) = %s' % (rel(S['sway_on']), rel(S['sway_off']), S['sway_params']))
if S['op5B']:
    rr = rows[S['op5B'] - 1]
    print('at the 0x5B tick: hero (%.2f, %.2f) HP %d ; child target direction %s (0 south, 8 west, 16 north, 24 east) ; child (%.2f, %.2f, z %.2f)' % (rr['hx'], rr['hy'], rr['hp'], rr['cdir'], rr['cx'], rr['cy'], rr['cz']))
if S['child_landed']:
    print('child ground flag first set: %s at (%.2f, %.2f, z %.2f)' % (rel(S['child_landed'][0]), S['child_landed'][1], S['child_landed'][2], S['child_landed'][3]))
else:
    print('child ground flag first set: never')
if S['money_up']:
    print('money %d -> %d at %s ; child position the tick before: %s ; child slot free at %s' % (S['money_up'][1], S['money_up'][2], rel(S['money_up'][0]), tuple(('%.2f' % v if isinstance(v, float) else v) for v in S.get('child_at_pickup_prev', ())), rel(S.get('child_free'))))
else:
    print('money: never changed (final %d) ; child slot free at %s' % (rows[-1]['money'], rel(S.get('child_free'))))
for h in S['hurts']:
    print('hero HP %d -> %d at %s ; current anim %d, target anim %d ; hero at (%.2f, %.2f)' % (h[1], h[2], rel(h[0]), h[3], h[4], h[5], h[6]))
if not S['hurts']:
    print('hero HP never changed (%d)' % rows[0]['hp'])
last = rows[-1]
print('end of run tick %d: rock program pc offset %d (6412 = start of C[75]), block z %.2f' % (last['t'], last['bpc'], last['bkz']))
print('hero at the end of the run: (%.2f, %.2f) HP %d money %d' % (last['hx'], last['hy'], last['hp'], last['money']))
print('uninitialised reads: %d' % len(R.m.uninit_reads))
if TSV:
    cols = ['t', 'K', 'hx', 'hy', 'hz', 'hp', 'hanim', 'htarg', 'money', 'bst', 'bx', 'by', 'bz', 'res', 'bpc', 'ops', 'cst', 'cx', 'cy', 'cz', 'cgr', 'cdir', 'sway']
    with open(TSV, 'w', newline='\n') as f:
        f.write('# integrated key, hero (%d, %d) %s, flags %s, events %d, K=%s\n' % (HX, HY, DIR, FLAGS, EVENTS, K))
        f.write('\t'.join(cols) + '\n')
        for r in rows:
            def fm(v):
                if v is None:
                    return '-'
                if isinstance(v, float):
                    return '%.2f' % v
                if isinstance(v, list):
                    return ','.join('%02X' % o for o in v if o != 0x00 and o != 0x37) or '.'
                return str(v)
            f.write('\t'.join(fm(r[c]) for c in cols) + '\n')
