"""vec_water2.py - h4f2 discovery (read-only): replayable vectors (every data word READ and WRITTEN, format of e20-h4b/bin/vec/README.txt) of the water-2 side of the shared pilot (item 0x2E), recorded on the REAL MIPS code of
ALUN_CD.EXE (France) by the TM machine of e20-h4b/bin/h (the copy ../vech), and compared with MY OWN model (w2model.py, written from the listings, not w1model.py).  Derived from vec_water1.py (h4f1): the helpers (View, stubs, compare,
replay) are copied ; the generators are new (item 0x2E only, a wider grid, the effect-mask families, a different seed).

  driver  0x80035790   item 0x2E (guard 0x800351B8 and cancel 0x800350C0 -> 0x80034C54 -> DestroyEntityNoFx 0x8003A774, and the full heal 0x80033274, are the REAL code ; SpawnWarpEntity 0x80039F58, CreateEffectEntity 0x8003BDD8
                       and PlaySoundEffect 0x800490FC are journalling stubs)
  cancel  0x80034C54   (called directly, with effect masks)
  heal    0x80033274   (called directly)

usage: python -B vec_water2.py OUTDIR [seed]
It also replays EVERY vector file from an EMPTY memory and prints the model-versus-binary result and the coverage."""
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
import w2model as W

OUT = sys.argv[1]
SEED = int(sys.argv[2]) if len(sys.argv) > 2 else 20261030
os.makedirs(OUT, exist_ok=True)
ENT0, STRIDE = F1.ENT0, F1.STRIDE
HERO = F1.HERO
ent = F1.ent
SHEET = 0x801E7000
EFFECT_RET = 0x801E8000
HEALCNT = W.HEALCNT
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


# ============================================================ the driver 0x80035790, item 0x2E ============================================================
BIRTH_TICKS = (40, 60, 80, 100, 120, 140)
PREFIX_MASKS = [0xFFFFFFFF, 0] + [(1 << k) - 1 for k in range(1, 12)] + [0b0101, 0b1010, 0b1000, 0b110]   # ones then refusals ("a reservoir that fills up"), and four that no reservoir produces


def gen_driver(R, n_random):
    m = V.TM()
    hook_stubs(m)
    vecs, errs = [], []
    cases = []
    base = dict(item=0x2E, phase=0, counter=0, heal=0, anim=0x33, slope=0, inuse=0x2E, spawn=True, count=4, hp=(5, 12), mask=0xFFFFFFFF)
    # (a) the table walk of the phase 0: every counter 0..200, the two animations of the cast, three counts of the table
    for ctr in range(0, 201):
        for anim in (0x32, 0x33):
            cases.append(dict(base, counter=ctr, anim=anim, count=R.choice([0, 3, 9, 63])))
    # (b) the births: the six ticks and their neighbours with the birth refused, and a negative / odd counter (the signed comparison)
    for ctr in BIRTH_TICKS:
        for d in (-1, 0, 1):
            cases.append(dict(base, counter=ctr + d, spawn=False))
    for ctr in (-1, -40, 0x80000000, 0xFFFF8000, 0x7FFFFFFF - 1000, 141, 142, 150, 159, 160, 255, 256, 1000, 0xFFFE):
        cases.append(dict(base, counter=ctr))
    # (c) the phase 1 : every heal counter 0..70 (the heal at the 30th, the end at the 60th), the hero life pairs, the masks of the eight rings
    for heal in range(0, 71):
        cases.append(dict(base, phase=1, counter=R.choice([150, 171, 200]), heal=heal, hp=(R.randrange(-5, 40), R.randrange(-5, 40)), mask=R.choice([0xFFFFFFFF, 0xFFFFFFFF, R.choice(PREFIX_MASKS)])))
    for hp, hpmax in ((5, 12), (0, 12), (-3, 12), (11, 12), (12, 12), (13, 12), (1, 1), (0, 0), (0x7FFFFFF0, 0x7FFFFFFF), (0x7FFFFFFF, 0x7FFFFFFF), (-1, -5), (3, -5), (1, 9), (4, 6), (1, 2), (0x80000000, 0x7FFFFFFF), (0x7FFFFFFF, 0x80000000)):
        for mask in PREFIX_MASKS:
            cases.append(dict(base, phase=1, counter=170, heal=29, hp=(hp, hpmax), mask=mask))
    # (d) the guard in the phases 0 and 1 : every animation, the slope, the item in use (0x2E : the water cancel ; 0x2D : the same function ; 0 : nothing ; 0x2B : the neutral entry)
    for phase in (0, 1):
        for anim in (0x31, 0x32, 0x33, 0x34, 0, 0x1D, 0x0F):
            for slope in (0, 4, 1):
                for inuse in (0x2E, 0x2D, 0, 0x2B):
                    for mask in (0xFFFFFFFF, 0, 0b1, 0b111, 0b1011):
                        for cnt in (0, 2, 6, 9, -1):
                            cases.append(dict(base, phase=phase, anim=anim, slope=slope, inuse=inuse, counter=R.choice([40, 100, 150]), heal=R.choice([0, 29]) if phase == 1 else 0, count=cnt, mask=mask, spawn=R.random() < 0.8))
    # (e) the phase 2 : no guard, the animation 0x34 holds, the sweep of the slots 1..count (included) for a type 0x13 with a duration above 0
    for anim in (0x34, 0x33, 0, 0x32, 0x31):
        for slope in (0, 4):
            for cnt in (-1, 0, 1, 2, 3, 6, 7, 8, 9, 63):
                for k in range(6):
                    cases.append(dict(base, phase=2, anim=anim, slope=slope, count=cnt, inuse=R.choice([0x2E, 0x2D, 0])))
    for ph in (3, -1, 0x7FFFFFFF, 0x80000000, 7):
        for anim in (0x34, 0x33):
            cases.append(dict(base, phase=ph, anim=anim))
    # (f) random
    for k in range(n_random):
        cases.append(dict(item=0x2E, phase=R.choice([0, 0, 1, 1, 1, 2, 2, 3, -1]),
                          counter=R.choice([0, 1, 39, 40, 41, 59, 60, 61, 79, 80, 81, 99, 100, 101, 119, 120, 121, 139, 140, 141, 200, 300, 0xFFFE, R.randrange(0, 400), -1, -40, 0x80000000, 0xFFFF8000]),
                          heal=R.choice([0, 1, 28, 29, 30, 31, 58, 59, 60, 61, 0x7FFFFFFF, 0x80000000, R.getrandbits(32), R.randrange(0, 70)]),
                          anim=R.choice([0x32, 0x33, 0x33, 0x34, 0x34, 0x31, 0, R.getrandbits(8)]), slope=R.choice([0, 0, 0, 4, 1, 4]), inuse=R.choice([0x2E, 0x2E, 0x2D, 0, 0x2B]),
                          spawn=R.random() < 0.85, count=R.choice([0, 1, 2, 3, 6, 11, 40, -1, 63]), hp=(R.randrange(-5, 40), R.randrange(-5, 40)),
                          mask=R.choice([0xFFFFFFFF, 0xFFFFFFFF, R.choice(PREFIX_MASKS), R.getrandbits(12)])))
    n = 0
    for c in cases:
        if c['counter'] >= 0xFFFF and c['counter'] < 0x80000000 and c['phase'] == 0:
            continue                                    # the table scan would run past the sentinel (documented, R5 of h4f1): not a case of the game
        m.cfg['ecount'] = 0
        prep_entities(m, R, c['count'] if c['count'] >= 0 else 0)
        if c['count'] < 0:
            m.poke(F1.COUNT, M32)
        m.poke(F1.PHASE, c['phase'] & M32)
        m.poke(F1.COUNTER, c['counter'] & M32)
        m.poke(HEALCNT, c['heal'] & M32)
        m.poke(F1.INUSE, c['inuse'])
        m.poke(HERO + 0x88, c['anim'])
        m.poke(HERO + 0x18C, c['slope'])
        m.poke(HERO + 0x114, R.randrange(0, 1200 << 16) & M32)
        m.poke(HERO + 0x118, R.randrange(0, 900 << 16) & M32)
        m.poke(HERO + 0x11C, R.choice([1, 2, 0x10001, R.getrandbits(24)]))
        m.poke(HERO + 0x14, c['hp'][0] & M32)
        m.poke(HERO + 0x18, c['hp'][1] & M32)
        m.poke(F1.RNG, R.choice([0x12345678, 0, 1, M32, R.getrandbits(32), R.getrandbits(32)]))
        statuses = {i: m.peeks(ent(i) + 0x10) for i in range(1, 64)}   # the status of every slot BEFORE the call (the pilot never reads it: kept so that the classes of T0 can be counted)
        orb = ent(13)                               # the entity the stub hands back (a fresh slot)
        for off in (0x70, 0x274, 0x278, 0x27C, 0x280, 0x284, 0x288, 0x28C, 0x290):
            m.poke(orb + off, 0x55AA0000 + off)
        cfg = {0x13: orb if c['spawn'] else 0}

        def model(view, c=c, cfg=cfg):
            return W.driver(view, c['item'], lambda t: cfg[t])
        vec, err, view = run_one(m, 0x80035790, (c['item'],), model, cfg, effect_mask=c['mask'], extra=dict(id=n, case=c, slot_status={str(i): statuses[i] for i in range(1, 64)}))
        n += 1
        if err:
            errs.append((n, c, err))
        vecs.append(vec)
    return vecs, errs, m


# ============================================================ the cancel 0x80034C54 (shared, remade with this seed) ============================================================
def gen_cancel(R, n):
    m = V.TM()
    hook_stubs(m)
    vecs, errs = [], []
    for k in range(n):
        count = R.choice([0, 1, 2, 3, 4, 5, 6, 7, 8, 11, 20, 63, -1])
        prep_entities(m, R, count if count >= 0 else 0, w290=False)
        if count < 0:
            m.poke(F1.COUNT, M32)
        mask = R.choice([0xFFFFFFFF, 0xFFFFFFFF, 0, 0b1, 0b11, 0b111, 0b1111, 0b11111, 0b111111, R.getrandbits(8)])
        view = View(m, mask)
        m.cfg['spawn'] = {}
        m.cfg['effect_mask'] = mask
        m.cfg['ecount'] = 0
        W.cancel_water(view)
        vec = V.run(m, 0x80034C54, ())
        if mask != 0xFFFFFFFF:
            vec['effect_mask'] = mask
        err = compare(view, vec, None)
        vec['id'] = k
        if err:
            errs.append((k, err))
        vecs.append(vec)
    return vecs, errs, m


# ============================================================ the full heal 0x80033274 ============================================================
def gen_heal_full(R):
    m = V.TM()
    hook_stubs(m)
    vecs, errs = [], []
    n = 0
    vals = [(5, 12), (0, 12), (-3, 12), (11, 12), (12, 12), (13, 12), (1, 1), (0, 0), (0x7FFFFFF0, 0x7FFFFFFF), (0x7FFFFFFF, 0x7FFFFFFF), (-1, -5), (3, -5), (1, 9), (1, 10), (1, 11), (4, 6), (4, 7), (1, 2),
            (0x80000000, 0x7FFFFFFF), (0x7FFFFFFF, 0x80000000), (-0x80000000, 0), (20, 40), (2, 40), (7, 8), (1, 3), (4, 12), (1, 40), (24, 24), (30, 30)]
    for _ in range(6):
        vals.append((R.randrange(-50, 120), R.randrange(-10, 120)))
    for a0_is_hero in (True, True, False):
        for hp, hpmax in vals:
            for mask in PREFIX_MASKS:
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
                W.heal_full(view, a0)
                vec = V.run(m, 0x80033274, (a0,))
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
    print('== driver 0x80035790 (item 0x2E)')
    vecs, errs, m = gen_driver(R, 3000)
    p = save('vec_water2_driver_80035790.json', '0x80035790', 'water-2 (item 0x2E) driver ; SpawnWarpEntity 0x80039F58 / CreateEffectEntity 0x8003BDD8 / PlaySoundEffect are journalling stubs (stub_spawn_ret = {type: pointer}, effect_mask = which effect calls return a slot) ; guard, general cancel, water cancel, the full heal 0x80033274 and DestroyEntityNoFx are the real code', vecs)
    print('  vectors', len(vecs), 'model mismatches', len(errs), errs[:2])
    print('  coverage driver %d/%d guard %d/%d cancel %d/%d destroyNoFx %d/%d healfull %d/%d' % (coverage(m, 0x80035790, 0x80035A84) + coverage(m, 0x800351B8, 0x80035204) + coverage(m, 0x80034C54, 0x80034D2C) + coverage(m, 0x8003A774, 0x8003A7B0) + coverage(m, 0x80033274, 0x800333AC)))
    miss = sorted(set(range(0x80035790, 0x80035A84, 4)) - set(m.cov))
    print('  driver words never executed:', [hex(a) for a in miss])
    total_err += len(errs) + replay_all(p)
    print('== cancel 0x80034C54')
    vecs, errs, m = gen_cancel(R, 700)
    p = save('vec_water2_cancel_80034C54.json', '0x80034C54', 'water cancel called directly ; CreateEffectEntity stubbed (journal, effect_mask) ; DestroyEntityNoFx real', vecs)
    print('  vectors', len(vecs), 'model mismatches', len(errs), errs[:2])
    print('  coverage cancel %d/%d destroyNoFx %d/%d' % (coverage(m, 0x80034C54, 0x80034D2C) + coverage(m, 0x8003A774, 0x8003A7B0)))
    total_err += len(errs) + replay_all(p)
    print('== heal_full 0x80033274')
    vecs, errs, m = gen_heal_full(R)
    p = save('vec_water2_heal_full_80033274.json', '0x80033274', 'water-2 full heal called directly ; CreateEffectEntity stubbed (journal, effect_mask)', vecs)
    print('  vectors', len(vecs), 'model mismatches', len(errs), errs[:2])
    print('  coverage heal_full %d/%d' % coverage(m, 0x80033274, 0x800333AC))
    total_err += len(errs) + replay_all(p)
    print('TOTAL problems', total_err)
    sys.exit(1 if total_err else 0)


if __name__ == '__main__':
    main()
