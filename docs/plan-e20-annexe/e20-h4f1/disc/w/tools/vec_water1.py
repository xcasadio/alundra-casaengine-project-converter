"""vec_water1.py - h4f1 discovery (read-only): replayable vectors (every data word READ and WRITTEN, format of e20-h4b/bin/vec/README.txt) of the water-1 functions, recorded on the REAL MIPS code of ALUN_CD.EXE
(France) by the TM machine of e20-h4b/bin/h (copied here as ../vech), and compared with MY OWN models (w1model.py).  Derived from vec_fire1.py (h4d2).

  driver  0x80035790   items 0x2D and 0x2E (guard 0x800351B8 and cancel 0x800350C0 -> 0x80034C54 -> DestroyEntityNoFx 0x8003A774, and the heals 0x80032F84 / 0x80033274, are the REAL code ; SpawnWarpEntity 0x80039F58, CreateEffectEntity
                        0x8003BDD8 and PlaySoundEffect 0x800490FC are journalling stubs: the vector carries stub_spawn_ret = {type: pointer}, effect_mask and the journal of their arguments)
  cancel  0x80034C54   (called directly)
  heal    0x80032F84   (called directly)  /  heal_full 0x80033274 (called directly)
  C75     0x8007BD8C   (the REAL query 0x8003AF70 + sort 0x8003AE04 and GetDirectionToTarget 0x8002E814 inside)

usage: python -B vec_water1.py OUTDIR [seed]
It also replays EVERY vector file from an EMPTY memory (vtrace.replay, hooks re-installed from the vector) and prints the model-versus-binary result and the coverage."""
import json
import os
import random
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'vech'))
sys.path.insert(0, HERE)
import vtrace as V
from machine import s32, M32
import f1model as F1
import w1model as W

OUT = sys.argv[1]
SEED = int(sys.argv[2]) if len(sys.argv) > 2 else 20261029
os.makedirs(OUT, exist_ok=True)
ENT0, STRIDE = F1.ENT0, F1.STRIDE
HERO = F1.HERO
ent = F1.ent
SHEET = 0x801E7000
EFFECT_RET = 0x801E8000
FRAME_LO, FRAME_HI = 0x801FF000, 0x801FFF00      # the callee's own stack frame AND the frames of its callees (the recursion of the sort): scratch, not part of the contract
V.FRAME_LO = FRAME_LO


class View:
    """a state view over the machine BEFORE the real call: reads memory, writes into an overlay; this is what the models use"""

    def __init__(self, m, effect_mask=0xFFFFFFFF):
        self.m = m
        self.o = {}
        self.j = []
        self.query_calls = []
        self.effect_mask = effect_mask
        self.ecount = 0

    def b(self, a):
        a &= M32
        return self.o[a] if a in self.o else self.m.ram[a & 0x1FFFFFFF]

    def g(self, a):
        return self.b(a) | self.b(a + 1) << 8 | self.b(a + 2) << 16 | self.b(a + 3) << 24

    def p(self, a, v):
        for i in range(4):
            self.o[(a + i) & M32] = (v >> (8 * i)) & 0xFF

    def eff(self):
        r = EFFECT_RET if (self.effect_mask >> self.ecount) & 1 else 0
        self.ecount += 1
        return r


def hook_stubs(m):
    cfg = {'spawn': {}, 'effect_mask': 0xFFFFFFFF, 'ecount': 0}
    m.cfg = cfg

    def spawn(mm):
        sp = mm.r[29]
        args = [mm.r[4], mm.r[5], mm.r[6], mm.r[7]] + [mm.peek(sp + 0x10), mm.peek(sp + 0x14), mm.peek(sp + 0x18)]
        mm.journal.append((0, 'spawn_39F58', [x & M32 for x in args]))
        mm.r[2] = cfg['spawn'].get(args[2] & M32, 0)

    def effect(mm):
        sp = mm.r[29]
        args = [mm.r[4], mm.r[5], mm.r[6], mm.r[7]] + [mm.peek(sp + 0x10), mm.peek(sp + 0x14)]
        mm.journal.append((0, 'effect_3BDD8', [x & M32 for x in args]))
        mm.r[2] = EFFECT_RET if (cfg['effect_mask'] >> cfg['ecount']) & 1 else 0
        cfg['ecount'] += 1

    def destroy(mm):
        mm.journal.append((0, 'destroy_3A59C', [mm.r[4] & M32, mm.r[5] & M32]))
        mm.r[2] = 0
    m.hooks[0x80039F58] = spawn
    m.hooks[0x8003BDD8] = effect
    m.hooks[0x8003A59C] = destroy


def replay_hooks(vec):
    h = {}
    sr = {int(k): v for k, v in vec.get('stub_spawn_ret', {}).items()}
    mask = vec.get('effect_mask', 0xFFFFFFFF)
    cnt = [0]

    def spawn(mm):
        mm.r[2] = sr.get(mm.r[6] & M32, 0)

    def effect(mm):
        mm.r[2] = EFFECT_RET if (mask >> cnt[0]) & 1 else 0
        cnt[0] += 1

    def destroy(mm):
        mm.r[2] = 0
    h[0x80039F58] = spawn
    h[0x8003BDD8] = effect
    h[0x8003A59C] = destroy
    return h


def norm_journal(js):
    out = []
    for j in js:
        k = j[1]
        a = j[2]
        if k == 'spawn_39F58':
            out.append(('spawn',) + tuple(a[:7]))
        elif k == 'effect_3BDD8':
            out.append(('effect',) + tuple(a[:6]))
        elif k == 'destroy_3A59C':
            out.append(('destroy', a[0], a[1]))
        elif k == 'sound':
            out.append(('sound', a & M32))
    return out


def norm_model_journal(js):
    out = []
    for j in js:
        j = tuple(j)
        out.append(j if j[0] != 'destroy' else ('destroy', j[1], j[2]))
    return out


def bytemap(writes):
    d = {}
    for a, n, v in writes:
        if FRAME_LO <= a < FRAME_HI:
            continue
        for i in range(n):
            d[(a + i) & M32] = (v >> (8 * i)) & 0xFF
    return d


def compare(view, vec, model_ret=None):
    """model overlay + journal + return versus the recorded real writes / journal / v0.  returns an error text or None"""
    real = bytemap(vec['writes'])
    if view.o != real:
        only_m = sorted(set(view.o) - set(real))[:4]
        only_r = sorted(set(real) - set(view.o))[:4]
        diff = [hex(a) for a in sorted(set(view.o) & set(real)) if view.o[a] != real[a]][:4]
        return 'writes differ: model-only %s real-only %s value-diff %s' % ([hex(x) for x in only_m], [hex(x) for x in only_r], diff)
    if model_ret is not None and ('ret' in vec) and (vec['ret'] & M32) != (model_ret & M32):
        return 'ret real %#x model %#x' % (vec['ret'], model_ret & M32)
    if norm_model_journal(view.j) != norm_journal(vec.get('journal', [])):
        return 'journal differs: model %s real %s' % (norm_model_journal(view.j), norm_journal(vec.get('journal', [])))
    return None


KINDS = (0x13, 0x13, 0x13, 0x14, 0x17, 0x15, 0x18, 0x10, 0x113)


def prep_entities(m, R, count, kinds=KINDS, status=(2, 2, 2, 3, 3, 4, 1, 0), w290=True):
    m.poke(F1.COUNT, count)
    for i in range(1, 64):
        e = ent(i)
        if i <= max(count, 0) + 2:
            m.poke(e + 0x10, R.choice(status))
            m.poke(e + 0x68, R.choice(kinds))
            m.poke(e + 0x20, R.choice([0, 0, 0, 3]))
            m.poke(e + 0x114, R.randrange(0, 1200 << 16) & M32)
            m.poke(e + 0x118, R.randrange(0, 900 << 16) & M32)
            m.poke(e + 0x11C, R.randrange(0, 200 << 16) & M32)
            m.poke(e + 4, 100 + i)
            m.poke(e + 0x1B8, ent(R.randrange(1, 64)) if R.random() < 0.25 else 0)
            m.poke(e + 0x28, ent(R.randrange(1, 64)) if R.random() < 0.2 else 0)
            if w290:
                m.poke(e + 0x290, R.choice([0, 0, -1, -7, 1, 2, 300, 0x7FFFFFFF, 0x80000000, R.randrange(-400, 400)]) & M32)
        else:
            m.poke(e + 0x10, 0)
            m.poke(e + 0x68, R.choice(kinds))
            m.poke(e + 0x1B8, 0)
            m.poke(e + 0x28, 0)
            if w290:
                m.poke(e + 0x290, R.choice([0, 5, -3]) & M32)


def run_one(m, fn, args, model_fn, cfg_spawn, effect_mask=0xFFFFFFFF, extra=None):
    """model on a view, then the real code; returns (vec, err, view)"""
    view = View(m, effect_mask)
    m.cfg['spawn'] = dict(cfg_spawn)
    m.cfg['effect_mask'] = effect_mask
    m.cfg['ecount'] = 0
    mret = model_fn(view)
    vec = V.run(m, fn, args)
    if cfg_spawn:
        vec['stub_spawn_ret'] = {str(k): v for k, v in cfg_spawn.items()}
    if effect_mask != 0xFFFFFFFF:
        vec['effect_mask'] = effect_mask
    if extra:
        vec.update(extra)
    err = compare(view, vec, mret)
    return vec, err, view


# ============================================================ the driver 0x80035790 ============================================================
def gen_driver(R, n_random):
    m = V.TM()
    hook_stubs(m)
    vecs, errs = [], []
    cases = []
    base = dict(item=0x2D, phase=0, counter=0, heal=0, anim=0x33, slope=0, inuse=0x2D, spawn=True, count=4, hp=(5, 12), mask=0xFFFFFFFF)
    # a deterministic grid over the decisions
    for item in (0x2D, 0x2E):
        for phase in (-1, 0, 1, 2, 3, 0x7FFFFFFF):
            for anim in (0x31, 0x32, 0x33, 0x34, 0):
                for slope in (0, 4):
                    for inuse in (item, 0, 0x2B):
                        for sp in (True, False):
                            for ctr, heal in ((0, 0), (40, 0), (60, 0), (80, 0), (41, 29), (40, 30), (100, 28), (150, 59), (150, 60), (150, 61), (3, 100)):
                                if phase not in (0, 1) and (not sp or (ctr, heal) != (40, 0)):
                                    continue
                                if phase == 0 and heal != 0:
                                    continue
                                if phase == 1 and ctr not in (0, 150):
                                    continue
                                cases.append(dict(base, item=item, phase=phase, anim=anim, slope=slope, inuse=inuse, spawn=sp, counter=ctr, heal=heal))
    for item in (0x2D, 0x2E):
        for ctr in range(0, 160):
            cases.append(dict(base, item=item, phase=0, counter=ctr, heal=0, anim=R.choice([0x32, 0x33, 0x33]), count=R.choice([0, 3, 9])))
        for hp, hpmax in ((5, 12), (0, 12), (-3, 12), (11, 12), (12, 12), (13, 12), (1, 1), (0, 0), (0x7FFFFFF0, 0x7FFFFFFF), (0x7FFFFFFF, 0x7FFFFFFF), (-1, -5), (3, -5), (1, 9), (1, 10), (1, 11), (4, 6), (4, 7), (1, 2)):
            for mask in (0xFFFFFFFF, 0, 0b0101, 0b1010):
                cases.append(dict(base, item=item, phase=1, counter=150, heal=29, hp=(hp, hpmax), mask=mask))
    for k in range(n_random):
        cases.append(dict(item=R.choice([0x2D, 0x2D, 0x2E]), phase=R.choice([0, 0, 1, 1, 1, 2, 2, 3, -1]),
                          counter=R.choice([0, 1, 39, 40, 41, 59, 60, 61, 79, 80, 81, 99, 100, 101, 120, 139, 140, 141, 300, 0xFFFE, R.randrange(0, 400), -1, -40, 0x80000000, 0xFFFF8000]),
                          heal=R.choice([0, 1, 28, 29, 30, 31, 58, 59, 60, 61, 0x7FFFFFFF, 0x80000000, R.getrandbits(32), R.randrange(0, 70)]),
                          anim=R.choice([0x32, 0x33, 0x33, 0x34, 0x34, 0x31, 0, R.getrandbits(8)]), slope=R.choice([0, 0, 0, 4, 1, 4]), inuse=R.choice([0x2D, 0x2D, 0x2E, 0, 0x2B]),
                          spawn=R.random() < 0.85, count=R.choice([0, 1, 2, 3, 6, 11, 40, -1, 63]), hp=(R.randrange(-5, 40), R.randrange(-5, 40)),
                          mask=R.choice([0xFFFFFFFF, 0xFFFFFFFF, R.getrandbits(12)])))
    n = 0
    for c in cases:
        if c['counter'] >= 0xFFFF and c['phase'] == 0:
            continue                                    # the table scan would run past the sentinel (documented): not a case of the game
        m.cfg['ecount'] = 0
        prep_entities(m, R, c['count'] if c['count'] >= 0 else 0)
        if c['count'] < 0:
            m.poke(F1.COUNT, M32)
        m.poke(F1.PHASE, c['phase'] & M32)
        m.poke(F1.COUNTER, c['counter'] & M32)
        m.poke(W.HEAL, c['heal'] & M32)
        m.poke(F1.INUSE, c['inuse'])
        m.poke(HERO + 0x88, c['anim'])
        m.poke(HERO + 0x18C, c['slope'])
        m.poke(HERO + 0x114, R.randrange(0, 1200 << 16) & M32)
        m.poke(HERO + 0x118, R.randrange(0, 900 << 16) & M32)
        m.poke(HERO + 0x11C, R.choice([1, 2, 0x10001, R.getrandbits(24)]))
        m.poke(HERO + 0x14, c['hp'][0] & M32)
        m.poke(HERO + 0x18, c['hp'][1] & M32)
        m.poke(F1.RNG, R.choice([0x12345678, 0, 1, M32, R.getrandbits(32), R.getrandbits(32)]))
        orb = ent(13)                               # the entity the stub hands back (a fresh slot)
        for off in (0x70, 0x274, 0x278, 0x27C, 0x280, 0x284, 0x288, 0x28C, 0x290):
            m.poke(orb + off, 0x55AA0000 + off)
        cfg = {0x13: orb if c['spawn'] else 0}

        def model(view, c=c, cfg=cfg):
            return W.driver(view, c['item'], lambda t: cfg[t])
        vec, err, view = run_one(m, 0x80035790, (c['item'],), model, cfg, effect_mask=c['mask'], extra=dict(id=n, case=c))
        n += 1
        if err:
            errs.append((n, c, err))
        vecs.append(vec)
    return vecs, errs, m


# ============================================================ the cancel 0x80034C54 ============================================================
def gen_cancel(R, n):
    m = V.TM()
    hook_stubs(m)
    vecs, errs = [], []
    for k in range(n):
        count = R.choice([0, 1, 2, 3, 5, 8, 11, 20, 63, -1])
        prep_entities(m, R, count if count >= 0 else 0, w290=False)
        if count < 0:
            m.poke(F1.COUNT, M32)
        view = View(m)
        m.cfg['spawn'] = {}
        m.cfg['ecount'] = 0
        W.cancel_water(view)
        vec = V.run(m, 0x80034C54, ())
        err = compare(view, vec, None)
        vec['id'] = k
        if err:
            errs.append((k, err))
        vecs.append(vec)
    return vecs, errs, m


# ============================================================ the heals ============================================================
def gen_heal(R, full):
    m = V.TM()
    hook_stubs(m)
    vecs, errs = [], []
    fn = 0x80033274 if full else 0x80032F84
    model = W.heal_full if full else W.heal_water
    n = 0
    vals = [(5, 12), (0, 12), (-3, 12), (11, 12), (12, 12), (13, 12), (1, 1), (0, 0), (0x7FFFFFF0, 0x7FFFFFFF), (0x7FFFFFFF, 0x7FFFFFFF), (-1, -5), (3, -5), (1, 9), (1, 10), (1, 11), (4, 6), (4, 7), (1, 2),
            (0x80000000, 0x7FFFFFFF), (0x7FFFFFFF, 0x80000000), (-0x80000000, 0), (20, 40), (2, 40), (7, 8), (1, 3)]
    for _ in range(3):
        vals.append((R.randrange(-50, 120), R.randrange(-10, 120)))
    for a0_is_hero in (True, True, False):
        for hp, hpmax in vals:
            for mask in (0xFFFFFFFF, 0, 0b0101, 0b1010, 0b0001, 0b1000):
                prep_entities(m, R, 3, w290=False)
                a0 = HERO if a0_is_hero else ent(R.randrange(1, 6))
                m.poke(a0 + 0x14, hp & M32)
                m.poke(a0 + 0x18, hpmax & M32)
                m.poke(HERO + 0x114, R.randrange(0, 1200 << 16) & M32)
                m.poke(HERO + 0x118, R.randrange(0, 900 << 16) & M32)
                m.poke(HERO + 0x11C, R.choice([1, 2, 0x10001, R.getrandbits(24)]))
                m.poke(F1.RNG, R.choice([0x12345678, 0, 1, M32, R.getrandbits(32), R.getrandbits(32)]))
                for off in (0x3C, 0x40, 0x54, 0x58, 0x5C):
                    m.poke(EFFECT_RET + off, R.getrandbits(32))
                view = View(m, mask)
                m.cfg['spawn'] = {}
                m.cfg['effect_mask'] = mask
                m.cfg['ecount'] = 0
                model(view, a0)
                vec = V.run(m, fn, (a0,))
                if mask != 0xFFFFFFFF:
                    vec['effect_mask'] = mask
                err = compare(view, vec, None)
                vec['id'] = n
                vec['a0_is_hero'] = a0_is_hero
                vec['binary_only'] = not a0_is_hero
                n += 1
                if err:
                    errs.append((n, err))
                vecs.append(vec)
    return vecs, errs, m


# ============================================================ C75 0x8007BD8C ============================================================
def build_sheets(m, R):
    for b in range(0, 16 * 0x20):
        m.poke8(SHEET + b, 0)
    for k in range(16):
        for t in range(0, 14):
            m.poke8(SHEET + 0x20 * k + 2 + t, R.choice([0x10, 0x10, 0x20, 0x80, 0xC0, 0x40, 0x00, 0x8F, 0x90]))


def dir_grid(m):
    """a (dx, dy) in 16.16 units for each of the 32 directions, found by calling the REAL GetDirectionToTarget 0x8002E814"""
    found = {}
    for r in (40, 90, 160):
        for dxp in range(-r, r + 1, 3):
            for dyp in range(-r, r + 1, 3):
                if dxp == 0 and dyp == 0:
                    continue
                d = m.call(0x8002E814, (dxp << 16) & M32, (dyp << 16) & M32) & M32
                found.setdefault(d, (dxp << 16, dyp << 16))
    return found


def world_for_query(m, R, a0, a_slot, hx, hy, count):
    """the query world, as e20-h4b/bin/h/b3_query.py builds it: statuses, filters, sheets, positions around the orb"""
    for i in range(1, 64):
        e = ent(i)
        if e == a0:
            continue
        m.poke(e + 0x10, R.choice([2, 2, 2, 3, 3, 0, 1, 4]))
        m.poke(e + 0x20, 0 if R.random() < 0.9 else 7)
        m.poke(e + 0x6C, R.choice([1, 1, 1, 0, 5, 9, 0x101, 4, 0x100, 0x84, 2]))
        m.poke(e + 0x1D0, 0 if R.random() < 0.9 else 1)
        m.poke(e + 0x1CC, 0 if R.random() < 0.9 else 1)
        m.poke(e + 0xB4, 0 if R.random() < 0.9 else 0x40)
        m.poke(e + 0x1C4, 0 if R.random() < 0.05 else SHEET + 0x20 * R.randrange(16))
        ox = R.choice([0, 8, 16, 24, 32, -8, -16, 40, 64, 100, 110, 119, 120, 121, 128, -110, -119, -120, -121, 160, -200])
        oy = R.choice([0, 8, 16, 24, 32, -8, -16, 40, 64, 0, 1, 70, -70, 100])
        m.poke(e + 0x114, (hx + (ox << 16) + R.choice([0, 0, 0, 0x4000])) & M32)
        m.poke(e + 0x118, (hy + (oy << 16)) & M32)


def gen_c75(R, n_random):
    m = V.TM()
    hook_stubs(m)
    vecs, errs = [], []
    dg = dir_grid(m)
    dirto = lambda dx, dy: m.call(0x8002E814, dx, dy) & M32
    build_sheets(m, R)
    n = 0
    modes = ['orbit'] * 5 + ['release'] * 4 + ['flight'] * 2
    for k in range(n_random):
        a_slot = R.randrange(1, 40)
        a0 = ent(a_slot)
        count = R.choice([0, 1, 2, 3, 5, 7, 9, 12, 20, 40, 63])
        prep_entities(m, R, count, w290=False)
        build_sheets(m, R)
        hx, hy = R.randrange(100 << 16, 300 << 16), R.randrange(100 << 16, 300 << 16)
        m.poke(a0 + 0x114, hx)
        m.poke(a0 + 0x118, hy)
        m.poke(a0 + 0x11C, R.randrange(0, 100 << 16) & M32)
        world_for_query(m, R, a0, a_slot, hx, hy, count)
        # the hero (HERO is slot 0)
        m.poke(HERO + 0x114, R.randrange(0, 600 << 16) & M32)
        m.poke(HERO + 0x118, R.randrange(0, 500 << 16) & M32)
        m.poke(HERO + 0x11C, R.randrange(0, 100 << 16) & M32)
        m.poke(HERO + 0xC4, R.choice([0, 0, 0x28000, -0x28000, 0x18000, R.randrange(-0x40000, 0x40000)]) & M32)
        m.poke(HERO + 0xC8, R.choice([0, 0, 0x14000, -0x14000, R.randrange(-0x40000, 0x40000)]) & M32)
        kind = R.choice(modes)
        p0 = R.choice([0, 1024, 2048, 3584, R.randrange(0, 4000)])
        p1 = R.choice([1024, 3072, 3584, 2048, R.randrange(0, 4000)])
        p2 = R.choice([0, 16, 32, 64, R.randrange(0, 200), -16 & M32])
        p3 = R.choice([7, 8, -6, 0, R.randrange(-30, 30)]) & M32
        mode = R.choice([0, 1, 1, 0, 2, 3, 0x40000001])
        target = p0 if mode == 0 else p1
        r = R.choice([0, target, target - p2, target - p2 - 1, target + p2, target - p2 + 1, target - 64 - p2, p0, p0 - 1, p0 + 1, R.randrange(-100, 4200), target + 1, target - 1])
        ang = R.choice([0, 255, 24, 85, 170, R.randrange(0, 256), R.getrandbits(32), -3 & M32])
        dur = {'orbit': R.choice([1, 2, 3, 300, 0x7FFFFFFF, 0x80000001, 5, 340]), 'release': R.choice([0, 1, 0, 1, 1]), 'flight': R.choice([-1, -2, -7, 0x80000000, 0xFFFFFFFF])}[kind]
        # a duration of 1 and a held Circle stay 1 (orbit) ; a duration of 1 not held becomes 0 (release) ; 0 held stays 0 (release again) ; -1 held stays -1 (flight)
        if kind == 'release' and R.random() < 0.3:
            dur = 0
        m.poke(a0 + 0x274, p0 & M32)
        m.poke(a0 + 0x278, p1 & M32)
        m.poke(a0 + 0x27C, p2 & M32)
        m.poke(a0 + 0x280, p3)
        m.poke(a0 + 0x284, mode & M32)
        m.poke(a0 + 0x288, r & M32)
        m.poke(a0 + 0x28C, ang & M32)
        m.poke(a0 + 0x290, dur & M32)
        m.poke(a0 + 0x6C, R.choice([0x32034, 0x32134, 0x34, R.getrandbits(32)]))
        m.poke(a0 + 0xB8, 0x1234)
        m.poke(a0 + 0xCC, 0x7777)
        m.poke(a0 + 0xD0, 0x6666)
        m.poke(0x80126F28, R.choice([0, 0, 0x20, 0x20, 0x2000, 0xFFFF, 0xFFDF]) & 0xFFFF)
        atk = 0x801E7800
        m.poke8(atk, R.choice([0x09, 0x09, 0x09, 0x89, 0x19, 0x0A, 0x49, 0xC9]))
        m.poke(a0 + 0x1C8, atk)
        for q in range(64):
            m.poke(F1.PTRS + 4 * q, 0xDEAD0000 + q)
            m.poke(F1.KEYS + 4 * q, 0xBEEF0000 + q)
        m.poke(0x801FFF10, F1.KEYS)
        m.poke(F1.RNG, R.choice([0x12345678, R.getrandbits(32), R.getrandbits(32), 0, M32]))
        view = View(m)
        W.c75(view, a0, dirto)
        vec = V.run(m, 0x8007BD8C, (a0,))
        err = compare(view, vec, None)
        vec['id'] = n
        vec['kind'] = kind
        vec['binary_only'] = (mode not in (0, 1))        # a mode word other than 0 or 1 reads another word of the entity (+0x27C, +0x280, +0x278 ...): no member of the DLL stands for that read
        n += 1
        if err:
            errs.append((n, kind, err))
        vecs.append(vec)
    # the range of the aimed drop (key < 0x3840, signed): exactly ONE eligible candidate, at chosen offsets; the corner (-32768, -32768) px gives the key 2^31, negative as an int, which the binary AIMS at
    offs = [(120, 0), (0, 120), (-120, 0), (0, -120), (119, 1), (119, 0), (121, 0), (120, 1), (120, -1), (1, 120), (85, 85), (84, 85), (100, 66), (100, 69), (-85, -85), (-32768, -32768), (-32768, 0), (0, -32768),
            (32767, 32767), (-32768, 32767), (-32768, -32767), (-32767, -32768), (60, 100), (0, 0), (1, 0)]
    for ox, oy in offs:
        for second in (False, True):
            prep_entities(m, R, 3, w290=False)
            for i in range(1, 64):
                m.poke(ent(i) + 0x10, 0)
            a0, cand = ent(7), ent(5)
            hx, hy = 300 << 16, 300 << 16
            for b in range(0x20):
                m.poke8(SHEET + b, 0x10)
            m.poke(F1.COUNT, 8)
            m.poke(a0 + 0x114, hx)
            m.poke(a0 + 0x118, hy)
            m.poke(a0 + 0x11C, 0)
            for e, (dx, dy), st in ((cand, (ox, oy), 2), (ent(6), (5, 5), 2 if second else 0)):
                m.poke(e + 0x10, st)
                m.poke(e + 0x20, 0)
                m.poke(e + 0x6C, 1)
                m.poke(e + 0x1CC, 0)
                m.poke(e + 0x1D0, 0)
                m.poke(e + 0xB4, 0)
                m.poke(e + 0x1C4, SHEET)
                m.poke(e + 0x114, (hx + (dx << 16)) & M32)
                m.poke(e + 0x118, (hy + (dy << 16)) & M32)
            m.poke(HERO + 0x114, 200 << 16)
            m.poke(HERO + 0x118, 200 << 16)
            m.poke(HERO + 0x11C, 0)
            m.poke(HERO + 0xC4, 0)
            m.poke(HERO + 0xC8, 0)
            for off, val in ((0x274, 1024), (0x278, 3072), (0x27C, 16), (0x280, 7), (0x284, 1), (0x288, 0), (0x28C, 0), (0x290, 1)):
                m.poke(a0 + off, val)
            m.poke(a0 + 0x6C, 0x32034)
            m.poke(0x80126F28, 0)
            atk = 0x801E7800
            m.poke8(atk, 0x09)
            m.poke(a0 + 0x1C8, atk)
            for q in range(64):
                m.poke(F1.PTRS + 4 * q, 0xDEAD0000 + q)
                m.poke(F1.KEYS + 4 * q, 0xBEEF0000 + q)
            m.poke(0x801FFF10, F1.KEYS)
            m.poke(F1.RNG, 0x12345678)
            view = View(m)
            W.c75(view, a0, dirto)
            vec = V.run(m, 0x8007BD8C, (a0,))
            err = compare(view, vec, None)
            vec['id'] = n
            vec['kind'] = 'release-range'
            vec['offset_px'] = [ox, oy]
            n += 1
            if err:
                errs.append((n, 'range', ox, oy, err))
            vecs.append(vec)
    return vecs, errs, m


def coverage(m, lo, hi):
    pcs = set(range(lo, hi, 4))
    return len(pcs & set(m.cov)), len(pcs)


def flag_binary_only(vecs):
    """a vector whose real run read a NON-ZERO +0x1B8 (attached active effect) or +0x28 (carrier) of an entity that DestroyEntityNoFx (0x8003A774) handled exercises two writes (+0x68 of the effect, +0x2C of the carrier)
    that the DLL's single-argument DestroyEntity does not port: binary_only = true, the adapter of a C# test skips it (the world keys never reach it: the orbs have neither)"""
    n = 0
    watch = {}
    for i in range(0, 64):
        watch[F1.ent(i) + 0x1B8] = True
        watch[F1.ent(i) + 0x28] = True
    for v in vecs:
        v['binary_only'] = bool(v.get('binary_only')) or any(a in watch and val != 0 for a, sz, val in v['reads'])
        n += v['binary_only']
    return n


def save(name, fn, note, vecs):
    nb = flag_binary_only(vecs)
    print('  binary_only vectors (child / carrier pointers, or a heal on an entity that is not the hero):', nb, 'of', len(vecs))
    path = os.path.join(OUT, name)
    json.dump({'function': fn, 'note': note, 'vectors': vecs}, open(path, 'w'), sort_keys=True, separators=(',', ':'))
    return path


def replay_all(path):
    d = json.load(open(path))
    bad = 0
    for v in d['vectors']:
        ok, msg = V.replay(v, hooks=replay_hooks(v))
        if not ok:
            bad += 1
            if bad <= 3:
                print('  REPLAY FAIL', os.path.basename(path), v.get('id'), msg)
    print('  replay from an EMPTY memory: %d/%d vectors reproduce the writes and the return value' % (len(d['vectors']) - bad, len(d['vectors'])))
    return bad


def main():
    R = random.Random(SEED)
    total_err = 0
    print('== driver 0x80035790')
    vecs, errs, m = gen_driver(R, 2500)
    p = save('vec_water1_driver_80035790.json', '0x80035790', 'water-1/2 driver; SpawnWarpEntity 0x80039F58 / CreateEffectEntity 0x8003BDD8 / PlaySoundEffect are journalling stubs (stub_spawn_ret = {type: pointer}, effect_mask = which effect calls return a slot); guard, general cancel, water cancel, the heals 0x80032F84 / 0x80033274 and DestroyEntityNoFx are the real code', vecs)
    print('  vectors', len(vecs), 'model mismatches', len(errs), errs[:2])
    print('  coverage driver %d/%d guard %d/%d cancel %d/%d destroyNoFx %d/%d heal %d/%d healfull %d/%d' % (coverage(m, 0x80035790, 0x80035A84) + coverage(m, 0x800351B8, 0x80035204) + coverage(m, 0x80034C54, 0x80034D2C) + coverage(m, 0x8003A774, 0x8003A7B0) + coverage(m, 0x80032F84, 0x800330FC) + coverage(m, 0x80033274, 0x800333AC)))
    miss = sorted(set(range(0x80035790, 0x80035A84, 4)) - set(m.cov))
    print('  driver words never executed:', [hex(a) for a in miss])
    total_err += len(errs) + replay_all(p)
    print('== cancel 0x80034C54')
    vecs, errs, m = gen_cancel(R, 500)
    p = save('vec_cancel_water_80034C54.json', '0x80034C54', 'water cancel called directly; CreateEffectEntity stubbed (journal); DestroyEntityNoFx real', vecs)
    print('  vectors', len(vecs), 'model mismatches', len(errs), errs[:2])
    print('  coverage cancel %d/%d destroyNoFx %d/%d' % (coverage(m, 0x80034C54, 0x80034D2C) + coverage(m, 0x8003A774, 0x8003A7B0)))
    total_err += len(errs) + replay_all(p)
    print('== heal 0x80032F84')
    vecs, errs, m = gen_heal(R, False)
    p = save('vec_heal_water_80032F84.json', '0x80032F84', 'water-1 heal called directly (a0 = the entity healed; the effects are made at the hero); CreateEffectEntity stubbed (journal, effect_mask)', vecs)
    print('  vectors', len(vecs), 'model mismatches', len(errs), errs[:2])
    print('  coverage heal %d/%d' % coverage(m, 0x80032F84, 0x800330FC))
    total_err += len(errs) + replay_all(p)
    print('== heal_full 0x80033274')
    vecs, errs, m = gen_heal(R, True)
    p = save('vec_heal_full_80033274.json', '0x80033274', 'water-2 heal called directly (h4f2, shared pilot); CreateEffectEntity stubbed (journal, effect_mask)', vecs)
    print('  vectors', len(vecs), 'model mismatches', len(errs), errs[:2])
    print('  coverage heal_full %d/%d' % coverage(m, 0x80033274, 0x800333AC))
    total_err += len(errs) + replay_all(p)
    print('== C75 0x8007BD8C')
    vecs, errs, m = gen_c75(R, 4000)
    p = save('vec_c75_8007BD8C.json', '0x8007BD8C', 'C75 (orb); the target query 0x8003AF70 + sort 0x8003AE04 and GetDirectionToTarget 0x8002E814 are real code; kind = orbit / release / flight', vecs)
    print('  vectors', len(vecs), 'model mismatches', len(errs), errs[:2])
    print('  coverage C75 %d/%d query %d/%d sort %d/%d dirto %d/%d' % (coverage(m, 0x8007BD8C, 0x8007C024) + coverage(m, 0x8003AF70, 0x8003B0E8) + coverage(m, 0x8003AE04, 0x8003AF70) + coverage(m, 0x8002E814, 0x8002E8A0)))
    miss = sorted(set(range(0x8007BD8C, 0x8007C024, 4)) - set(m.cov))
    print('  C75 words never executed:', [hex(a) for a in miss])
    total_err += len(errs) + replay_all(p)
    print('TOTAL problems', total_err)
    sys.exit(1 if total_err else 0)


if __name__ == '__main__':
    main()
