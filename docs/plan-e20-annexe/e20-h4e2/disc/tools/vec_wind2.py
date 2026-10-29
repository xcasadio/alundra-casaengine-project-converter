"""vec_wind2.py - h4e2 discovery (read-only): replayable vectors (every data word READ and WRITTEN, format of e20-h4b/bin/vec/README.txt) of the wind-2 functions, recorded on the REAL MIPS code of ALUN_CD.EXE (France)
by the TM machine of e20-h4b/bin/h (copied as ../vech), and compared with MY OWN models (w2model.py).  Adapted from vec_fire1.py (h4d2).

  driver  0x80036218   (guard 0x800351B8 and cancel 0x800350C0 -> 0x80034EC4 are the REAL code ; SpawnWarpEntity 0x80039F58 and CreateEffectEntity 0x8003BDD8 are journalling stubs: the vector carries
                        stub_spawn_ret = {type: pointer}, stub_effect_ret = [pointer or 0, ...] (the successive answers of the effect stub) and the journal of their arguments)
  cancel  0x80034EC4   (called directly; same stubs)
  C65     0x8007AF20   (the REAL query 0x8003AF70 + sort 0x8003AE04 and GetDirectionToTarget 0x8002E814 inside; the model has its OWN port of the direction function)
  dirto   0x8002E814   (the real function against the port, a grid and random differences)

usage: python -B vec_wind2.py OUTDIR [seed]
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
import w2model as F

OUT = sys.argv[1]
SEED = int(sys.argv[2]) if len(sys.argv) > 2 else 20261029
os.makedirs(OUT, exist_ok=True)
ENT0, STRIDE = F.ENT0, F.STRIDE
HERO = F.HERO
ent = F.ent
SHEET = 0x801E7000
EFFECT_RET = 0x801E8000
FRAME_LO, FRAME_HI = 0x801FF000, 0x801FFF00      # the callee's own stack frame AND the frames of its callees (the recursion of the sort): scratch, not part of the contract
V.FRAME_LO = FRAME_LO


class View:
    """a state view over the machine BEFORE the real call: reads memory, writes into an overlay; this is what the models use"""

    def __init__(self, m):
        self.m = m
        self.o = {}
        self.j = []
        self.query_calls = []

    def b(self, a):
        a &= M32
        return self.o[a] if a in self.o else self.m.ram[a & 0x1FFFFFFF]

    def g(self, a):
        return self.b(a) | self.b(a + 1) << 8 | self.b(a + 2) << 16 | self.b(a + 3) << 24

    def p(self, a, v):
        for i in range(4):
            self.o[(a + i) & M32] = (v >> (8 * i)) & 0xFF


def hook_stubs(m):
    cfg = {'spawn': {}, 'effect': []}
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
        q = cfg['effect']
        mm.r[2] = q.pop(0) if q else EFFECT_RET
    m.hooks[0x80039F58] = spawn
    m.hooks[0x8003BDD8] = effect


def replay_hooks(vec):
    h = {}
    sr = {int(k): v for k, v in vec.get('stub_spawn_ret', {}).items()}
    er = list(vec.get('stub_effect_ret', []))

    def spawn(mm):
        mm.r[2] = sr.get(mm.r[6] & M32, 0)

    def effect(mm):
        mm.r[2] = er.pop(0) if er else EFFECT_RET
    h[0x80039F58] = spawn
    h[0x8003BDD8] = effect
    return h


def norm_journal(js):
    out = []
    for j in js:
        k = j[1]
        a = list(j[2])
        if k == 'spawn_39F58':
            out.append(('spawn', a[0], a[1], a[2], a[3], a[4], a[5], a[6]))
        elif k == 'effect_3BDD8':
            out.append(('effect', a[0], a[1], a[2], a[3], a[4], a[5]))
    return out


def norm_model_journal(js):
    return [tuple(j) for j in js if j[0] in ('spawn', 'effect')]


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


def prep_entities(m, R, count, kinds=(0x18, 0x18, 0x19, 0x14, 0x17, 0x10, 0x113), status=(2, 2, 2, 3, 3, 4, 1, 0)):
    m.poke(F.COUNT, count & M32)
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
            m.poke(e + 0x1B8, 0)
            m.poke(e + 0x28, 0)
        else:
            m.poke(e + 0x10, 0)
            m.poke(e + 0x68, R.choice(kinds))
            m.poke(e + 0x1B8, 0)
            m.poke(e + 0x28, 0)


def run_one(m, fn, args, model_fn, spawn_cfg, effects, extra=None):
    """model on a view, then the real code; returns (vec, err)"""
    view = View(m)
    m.cfg['spawn'] = dict(spawn_cfg)
    m.cfg['effect'] = list(effects)
    mret = model_fn(view)
    m.cfg['effect'] = list(effects)
    vec = V.run(m, fn, args)
    if spawn_cfg:
        vec['stub_spawn_ret'] = {str(k): v for k, v in spawn_cfg.items()}
    vec['stub_effect_ret'] = list(effects)
    if extra:
        vec.update(extra)
    err = compare(view, vec, mret)
    return vec, err, view


def effect_list(R, k):
    """the answers of the effect stub: usually a pointer, sometimes 0 (a full reservoir)"""
    mode = R.choice(['all', 'all', 'all', 'none', 'mixed', 'mixed'])
    if mode == 'all':
        return []
    if mode == 'none':
        return [0] * k
    return [EFFECT_RET if R.random() < 0.6 else 0 for _ in range(k)]


# ============================================================ the driver 0x80036218 ============================================================
def gen_driver(R, n_random):
    m = V.TM()
    hook_stubs(m)
    vecs, errs = [], []
    cases = []
    base = dict(phase=0, counter=0, anim=0x33, slope=0, inuse=0x32, spawn_tor=True, ident_same=True, ptr_slot=5, count=4, tors=1)
    # a deterministic grid over the decisions
    for phase in (-1, 0, 1, 2, 3, 0x7FFFFFFF):
        for anim in (0x31, 0x32, 0x33, 0x34, 0):
            for slope in (0, 4):
                for inuse in (0x32, 0, 0x2B, 0x31, 0x70):
                    for st in (True, False):
                        for same in (True, False):
                            if phase not in (0, 1) and (not st or not same):
                                continue
                            if phase == 0 and not same:
                                continue
                            cases.append(dict(base, phase=phase, anim=anim, slope=slope, inuse=inuse, spawn_tor=st, ident_same=same))
    for k in range(n_random):
        cases.append(dict(phase=R.choice([0, 1, 1, 1, 2, 3, -1]), counter=R.choice([0, 1, 7, 8, 9, 31, 32, 33, 100, 214, 0x7FFFFFF8, 0x7FFFFFFF, 0x80000000, R.getrandbits(32)]),
                          anim=R.choice([0x32, 0x33, 0x33, 0x34, 0x31, 0, R.getrandbits(8)]), slope=R.choice([0, 0, 0, 4, 1, 4]), inuse=R.choice([0x32, 0x32, 0, 0x2B, 0x31, 0x70]),
                          spawn_tor=R.random() < 0.85, ident_same=R.random() < 0.7, ptr_slot=R.randrange(1, 12), count=R.choice([0, 1, 2, 3, 6, 11, 40, 63]), tors=R.choice([0, 1, 1, 2, 3])))
    for n, c in enumerate(cases):
        prep_entities(m, R, c['count'])
        # the cancel acts on the tornadoes at the status 2: make some
        for t in range(c['tors']):
            slot = R.randrange(1, 40)
            e = ent(slot)
            m.poke(e + 0x68, 0x18)
            m.poke(e + 0x10, R.choice([2, 2, 3, 4]))
            if slot > m.peek(F.COUNT) and R.random() < 0.5:
                m.poke(F.COUNT, slot)
        ph = c['phase'] & M32
        m.poke(F.PHASE, ph)
        m.poke(F.COUNTER, c['counter'])
        m.poke(F.INUSE, c['inuse'])
        m.poke(HERO + 0x88, c['anim'])
        m.poke(HERO + 0x18C, c['slope'])
        m.poke(HERO + 0x114, R.randrange(0, 1200 << 16) & M32)
        m.poke(HERO + 0x118, R.randrange(0, 900 << 16) & M32)
        m.poke(HERO + 0x11C, R.choice([1, 2, 0x10001, R.getrandbits(24)]))
        m.poke(F.RNG, R.choice([0x12345678, 0, 1, M32, R.getrandbits(32), R.getrandbits(32)]))
        pe = ent(c['ptr_slot'])
        m.poke(pe + 4, 5000 + c['ptr_slot'])
        m.poke(F.PTR, pe)
        m.poke(F.IDENT, 5000 + c['ptr_slot'] if c['ident_same'] else R.choice([0, 1, 4999 + c['ptr_slot'], 6000]))
        tor = ent(13)                                   # the entity the stub hands back (a fresh slot)
        m.poke(tor + 4, R.choice([7, 0, 0x7FFFFFFF, 9999]))
        cfg = {0x18: tor if c['spawn_tor'] else 0}
        eff = effect_list(R, 48)

        def model(view, c=c, cfg=cfg, eff=eff):
            q = list(eff)
            return F.driver(view, lambda t: cfg[t], lambda: q.pop(0) if q else EFFECT_RET)
        vec, err, view = run_one(m, 0x80036218, (), model, cfg, eff, extra=dict(id=n, case=c))
        if err:
            errs.append((n, c, err))
        vecs.append(vec)
    return vecs, errs, m


# ============================================================ the cancel 0x80034EC4 ============================================================
def gen_cancel(R, n):
    m = V.TM()
    hook_stubs(m)
    vecs, errs = [], []
    for k in range(n):
        count = R.choice([0, 1, 2, 3, 5, 8, 11, 20, 63, -1])
        prep_entities(m, R, count if count >= 0 else 0)
        if count < 0:
            m.poke(F.COUNT, M32)
        m.poke(F.RNG, R.choice([0x12345678, 0, 1, M32, R.getrandbits(32), R.getrandbits(32)]))
        eff = effect_list(R, 48 * 3)
        m.cfg['spawn'] = {}
        m.cfg['effect'] = list(eff)
        view = View(m)
        q = list(eff)
        F.cancel_wind2(view, lambda: q.pop(0) if q else EFFECT_RET)
        m.cfg['effect'] = list(eff)
        vec = V.run(m, 0x80034EC4, ())
        vec['stub_effect_ret'] = list(eff)
        err = compare(view, vec, None)
        vec['id'] = k
        if err:
            errs.append((k, err))
        vecs.append(vec)
    return vecs, errs, m


# ============================================================ C65 0x8007AF20 ============================================================
def build_sheets(m, R):
    for b in range(0, 16 * 0x20):
        m.poke8(SHEET + b, 0)
    for k in range(16):
        for t in range(0, 14):
            m.poke8(SHEET + 0x20 * k + 2 + t, R.choice([0x10, 0x10, 0x20, 0x80, 0xC0, 0x40, 0x00, 0x8F, 0x90]))


def gen_c65(R, n_random):
    m = V.TM()
    hook_stubs(m)
    vecs, errs = [], []
    build_sheets(m, R)
    n = 0
    # (1) the window grid: one candidate, offsets around the edges of |dx| <= 0x1400000 and |dy| <= 0xF00000, in raw units, all four signs
    for dxu in (0, 1, 0x10000, 0x13FFFFF, 0x1400000, 0x1400001, 0x1410000, 0x2000000, 0x80000000):
        for dyu in (0, 1, 0x10000, 0xEFFFFF, 0xF00000, 0xF00001, 0xF10000, 0x1000000, 0x80000000):
            for sx in (1, -1):
                for sy in (1, -1):
                    a0 = ent(2)
                    prep_entities(m, R, 6)
                    for i in range(1, 64):
                        m.poke(ent(i) + 0x10, 0)
                    cand = ent(4)
                    m.poke(F.COUNT, 5)
                    m.poke(cand + 0x10, 2)
                    m.poke(cand + 0x20, 0)
                    m.poke(cand + 0x6C, 1)
                    m.poke(cand + 0x1D0, 0)
                    m.poke(cand + 0x1CC, 0)
                    m.poke(cand + 0xB4, 0)
                    m.poke(cand + 0x1C4, SHEET)
                    m.poke(a0 + 0x114, 600 << 16)
                    m.poke(a0 + 0x118, 400 << 16)
                    m.poke(cand + 0x114, (600 << 16) + sx * dxu)
                    m.poke(cand + 0x118, (400 << 16) + sy * dyu)
                    m.poke(cand + 0xCC, 0x11111111)
                    m.poke(cand + 0xD0, 0x22222222)
                    atk = 0x801E7800
                    m.poke8(atk, 0x0B)
                    m.poke(a0 + 0x1C8, atk)
                    view = View(m)
                    F.c65(view, a0)
                    vec = V.run(m, 0x8007AF20, (a0,))
                    err = compare(view, vec, None)
                    vec['id'] = n
                    vec['kind'] = 'window'
                    vec['dx'] = sx * dxu
                    vec['dy'] = sy * dyu
                    n += 1
                    if err:
                        errs.append((n, 'window', sx * dxu, sy * dyu, err))
                    vecs.append(vec)
    # (1b) tiny raw differences (below one pixel and just above): the thresholds of the direction function (0xF, 0x1F, ...) and its table rows
    for dxu in (0, 1, 7, 0xF, 0x10, 0x11, 0x1E, 0x1F, 0x20, 0x21, 0x3F, 0x40, 0x41):
        for dyu in (0, 1, 7, 0xF, 0x10, 0x11, 0x1F, 0x20, 0x40, 0x41):
            for sx, sy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
                a0 = ent(2)
                prep_entities(m, R, 6)
                for i in range(1, 64):
                    m.poke(ent(i) + 0x10, 0)
                cand = ent(4)
                m.poke(F.COUNT, 5)
                for off, v in ((0x10, 2), (0x20, 0), (0x6C, 1), (0x1D0, 0), (0x1CC, 0), (0xB4, 0), (0x1C4, SHEET)):
                    m.poke(cand + off, v)
                m.poke(a0 + 0x114, 600 << 16)
                m.poke(a0 + 0x118, 400 << 16)
                m.poke(cand + 0x114, ((600 << 16) + sx * dxu) & M32)
                m.poke(cand + 0x118, ((400 << 16) + sy * dyu) & M32)
                atk = 0x801E7800
                m.poke8(atk, 0x0B)
                m.poke(a0 + 0x1C8, atk)
                view = View(m)
                F.c65(view, a0)
                vec = V.run(m, 0x8007AF20, (a0,))
                err = compare(view, vec, None)
                vec['id'] = n
                vec['kind'] = 'tiny'
                vec['dx'] = sx * dxu
                vec['dy'] = sy * dyu
                n += 1
                if err:
                    errs.append((n, 'tiny', sx * dxu, sy * dyu, err))
                vecs.append(vec)
    # (2) one candidate per direction of the 32 (found with the real 0x8002E814): the push of each index
    dg = {}
    for r in (30, 90, 200):
        for dxp in range(-r, r + 1, 5):
            for dyp in range(-r, r + 1, 5):
                if dxp == 0 and dyp == 0:
                    continue
                d = m.call(0x8002E814, (dxp << 16) & M32, (dyp << 16) & M32) & M32
                dg.setdefault(d, []).append((dxp << 16, dyp << 16))
    for d, lst in sorted(dg.items()):
        for dx, dy in lst[:3]:
            a0 = ent(2)
            prep_entities(m, R, 6)
            for i in range(1, 64):
                m.poke(ent(i) + 0x10, 0)
            cand = ent(4)
            m.poke(F.COUNT, 5)
            for off, v in ((0x10, 2), (0x20, 0), (0x6C, 1), (0x1D0, 0), (0x1CC, 0), (0xB4, 0), (0x1C4, SHEET)):
                m.poke(cand + off, v)
            m.poke(a0 + 0x114, 600 << 16)
            m.poke(a0 + 0x118, 400 << 16)
            m.poke(cand + 0x114, ((600 << 16) + dx) & M32)
            m.poke(cand + 0x118, ((400 << 16) + dy) & M32)
            atk = 0x801E7800
            m.poke8(atk, 0x0B)
            m.poke(a0 + 0x1C8, atk)
            view = View(m)
            F.c65(view, a0)
            vec = V.run(m, 0x8007AF20, (a0,))
            err = compare(view, vec, None)
            vec['id'] = n
            vec['kind'] = 'direction'
            vec['dir'] = d
            n += 1
            if err:
                errs.append((n, 'direction', d, err))
            vecs.append(vec)
    # (3) random worlds: statuses, filters, sheets, positions around the tornado (the window edges, the sort, the bound), attack bytes, a null attack pointer (flagged)
    for k in range(n_random):
        a_slot = R.randrange(1, 40)
        a0 = ent(a_slot)
        count = R.choice([0, 1, 2, 3, 5, 7, 9, 12, 20, 40, 63])
        prep_entities(m, R, count)
        build_sheets(m, R)
        hx, hy = R.randrange(400 << 16, 800 << 16), R.randrange(300 << 16, 600 << 16)
        m.poke(a0 + 0x114, hx)
        m.poke(a0 + 0x118, hy)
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
            ox = R.choice([0, 8, 16, 40, 64, 160, 300, 319, 320, 321, 330, -8, -40, -200, -320, -321, 500, 0])
            oy = R.choice([0, 8, 16, 40, 64, 160, 239, 240, 241, 250, -8, -40, -240, -241, 300, 0])
            m.poke(e + 0x114, (hx + (ox << 16) + R.choice([0, 0, 0, 0x4000, 1, -1])) & M32)
            m.poke(e + 0x118, (hy + (oy << 16) + R.choice([0, 0, 0, 0x4000, 1, -1])) & M32)
            m.poke(e + 0xCC, 0x11111111)
            m.poke(e + 0xD0, 0x22222222)
        noatk = R.random() < 0.04
        atk = 0x801E7800
        m.poke8(atk, R.choice([0x0B, 0x0B, 0x0B, 0x8B, 0x1B, 0x09, 0x0A]))
        m.poke(a0 + 0x1C8, 0 if noatk else atk)
        for q in range(64):
            m.poke(F.PTRS + 4 * q, 0xDEAD0000 + q)
            m.poke(F.KEYS + 4 * q, 0xBEEF0000 + q)
        view = View(m)
        F.c65(view, a0)
        vec = V.run(m, 0x8007AF20, (a0,))
        err = compare(view, vec, None)
        vec['id'] = n
        vec['kind'] = 'random' + (':noattack' if noatk else '')
        vec['noattack'] = bool(noatk)
        n += 1
        if err:
            errs.append((n, 'random', err))
        vecs.append(vec)
    return vecs, errs, m


def check_dirto(R):
    """the ported direction function against the real one: a full grid and random raw differences (the machine call is the oracle)"""
    m = V.TM()
    bad = 0
    tot = 0
    for dx in range(-300, 301, 1):
        for dy in range(-300, 301, 7):
            tot += 1
            if m.call(0x8002E814, dx & M32, dy & M32) & M32 != F.dirto(dx, dy):
                bad += 1
    for _ in range(20000):
        k = R.choice([8, 14, 20, 26, 28])
        dx, dy = R.randrange(-(1 << k), 1 << k), R.randrange(-(1 << k), 1 << k)
        tot += 1
        if m.call(0x8002E814, dx & M32, dy & M32) & M32 != F.dirto(dx, dy):
            bad += 1
    return bad, tot


def coverage(m, lo, hi):
    pcs = set(range(lo, hi, 4))
    return len(pcs & set(m.cov)), len(pcs)


def save(name, fn, note, vecs):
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
    print('== dirto 0x8002E814 (port versus real)')
    bad, tot = check_dirto(R)
    print('  %d inputs, %d differences' % (tot, bad))
    total_err += bad
    print('== driver 0x80036218')
    vecs, errs, m = gen_driver(R, 1500)
    p = save('vec_wind2_driver_80036218.json', '0x80036218', 'wind-2 driver; SpawnWarpEntity 0x80039F58 / CreateEffectEntity 0x8003BDD8 are journalling stubs (stub_spawn_ret = {type: pointer}, stub_effect_ret = [pointers]); guard, general cancel and the wind-2 cancel are the real code', vecs)
    print('  vectors', len(vecs), 'model mismatches', len(errs), errs[:2])
    print('  coverage driver %d/%d guard %d/%d general cancel %d/%d wind2 cancel %d/%d' % (coverage(m, 0x80036218, 0x8003634C) + coverage(m, 0x800351B8, 0x80035204) + coverage(m, 0x800350C0, 0x800351B8) + coverage(m, 0x80034EC4, 0x800350C0)))
    miss = sorted(set(range(0x80036218, 0x8003634C, 4)) - set(m.cov))
    print('  driver words never executed:', [hex(a) for a in miss])
    total_err += len(errs) + replay_all(p)
    print('== cancel 0x80034EC4')
    vecs, errs, m = gen_cancel(R, 500)
    p = save('vec_cancel_wind2_80034EC4.json', '0x80034EC4', 'wind-2 cancel called directly; CreateEffectEntity stubbed (journal, stub_effect_ret)', vecs)
    print('  vectors', len(vecs), 'model mismatches', len(errs), errs[:2])
    print('  coverage cancel %d/%d' % coverage(m, 0x80034EC4, 0x800350C0))
    miss = sorted(set(range(0x80034EC4, 0x800350C0, 4)) - set(m.cov))
    print('  cancel words never executed:', [hex(a) for a in miss])
    total_err += len(errs) + replay_all(p)
    print('== C65 0x8007AF20')
    vecs, errs, m = gen_c65(R, 2500)
    p = save('vec_c65_8007AF20.json', '0x8007AF20', 'C65 (tornado); the target query 0x8003AF70 + sort 0x8003AE04 and GetDirectionToTarget 0x8002E814 are real code; kind window = the edges of the window, direction = one candidate per direction, random = random worlds (noattack: the attack pointer +0x1C8 is null, the byte read at the address 0 has no oracle)', vecs)
    print('  vectors', len(vecs), 'model mismatches', len(errs), errs[:2])
    print('  coverage C65 %d/%d query %d/%d sort %d/%d dirto %d/%d' % (coverage(m, 0x8007AF20, 0x8007B04C) + coverage(m, 0x8003AF70, 0x8003B0E8) + coverage(m, 0x8003AE04, 0x8003AF70) + coverage(m, 0x8002E814, 0x8002E910)))
    miss = sorted(set(range(0x8007AF20, 0x8007B04C, 4)) - set(m.cov))
    print('  C65 words never executed:', [hex(a) for a in miss])
    total_err += len(errs) + replay_all(p)
    print('TOTAL problems', total_err)
    sys.exit(1 if total_err else 0)


if __name__ == '__main__':
    main()
