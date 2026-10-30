"""vec_selftest_w2.py - h4f2 discovery (read-only): the SELF-CONTAINED use of the water-2 vector files, the way a C# adapter will use them: load "reads" into a sparse memory (nothing else is readable), run MY model
(w2model.py) on it, compare its writes / journal / return with the recorded ones.  Used (a) to show the vectors are complete for the model (0 mismatch), (b) to run MUTANTS of the model against the COMPARABLE vectors
(every mutant must be killed by at least one vector ; the number of killers is printed).  Derived from vec_selftest_w1.py (h4f1).
usage: python -B vec_selftest_w2.py VECDIR [H4F1_VECDIR]
  VECDIR      the three files of vec_water2.py
  H4F1_VECDIR (optional) the files of the h4f1 annex (disc/vec/): the item-0x2E vectors of its driver file, its cancel file and its full-heal file are replayed too."""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import w2model as W

M = 0xFFFFFFFF
VEC = sys.argv[1]
VEC1 = sys.argv[2] if len(sys.argv) > 2 else None
FRAME_LO, FRAME_HI = 0x801FF000, 0x801FFF00
EFFECT_RET = 0x801E8000


class Unlisted(Exception):
    pass


class SView:
    def __init__(self, vec):
        self.mem = {}
        for a, n, v in vec['reads']:
            for i in range(n):
                self.mem[a + i] = (v >> (8 * i)) & 0xFF
        self.o = {}
        self.j = []
        self.effect_mask = vec.get('effect_mask', 0xFFFFFFFF)
        self.ecount = 0

    def b(self, a):
        a &= M
        if a in self.o:
            return self.o[a]
        if a in self.mem:
            return self.mem[a]
        raise Unlisted(hex(a))

    def g(self, a):
        return self.b(a) | self.b(a + 1) << 8 | self.b(a + 2) << 16 | self.b(a + 3) << 24

    def p(self, a, v):
        for i in range(4):
            self.o[(a + i) & M] = (v >> (8 * i)) & 0xFF

    def eff(self):
        r = EFFECT_RET if (self.effect_mask >> self.ecount) & 1 else 0
        self.ecount += 1
        return r


def real_bytes(vec):
    d = {}
    for a, n, v in vec['writes']:
        if FRAME_LO <= a < FRAME_HI:
            continue
        for i in range(n):
            d[(a + i) & M] = (v >> (8 * i)) & 0xFF
    return d


def norm_real(js):
    out = []
    for j in js:
        k, a = j[1], j[2]
        if k == 'spawn_39F58':
            out.append(('spawn',) + tuple(a[0:7]))
        elif k == 'effect_3BDD8':
            out.append(('effect',) + tuple(a[0:6]))
        elif k == 'destroy_3A59C':
            out.append(('destroy', a[0], a[1]))
        elif k == 'sound':
            out.append(('sound', a & M))
    return out


def run_vector(vec, impl):
    v = SView(vec)
    try:
        ret = impl(v, vec)
    except Unlisted:
        return False
    except (RecursionError, IndexError, KeyError, NotImplementedError, ValueError):
        return False
    if v.o != real_bytes(vec):
        return False
    if ret is not None and (ret & M) != (vec['ret'] & M):
        return False
    if [tuple(x) for x in v.j] != norm_real(vec.get('journal', [])):
        return False
    return True


def impl_driver(view, vec):
    sr = {int(k): v for k, v in vec.get('stub_spawn_ret', {}).items()}
    return W.driver(view, int(vec['args'][0]), lambda t: sr.get(t, 0))


def impl_cancel(view, vec):
    W.cancel_water(view)


def impl_heal_full(view, vec):
    W.heal_full(view, int(vec['args'][0]))


def load(d, name):
    return json.load(open(os.path.join(d, name)))['vectors']


def patched(fn, src_from, src_to):
    """a mutated copy of a model function by replacing a source text (text mutation of w2model.py)"""
    import inspect
    src = inspect.getsource(fn)
    if src_from not in src:
        raise ValueError('mutation site not found: ' + src_from + ' in ' + fn.__name__)
    ns = dict(W.__dict__)
    exec(src.replace(src_from, src_to), ns)
    return ns[fn.__name__]


def classify(vecs):
    out = {}
    for v in vecs:
        c = v.get('case') or {}
        out.setdefault('binary_only' if v.get('binary_only') else 'comparable', []).append(v)
    return out


def main():
    suites = {
        'driver': (load(VEC, 'vec_water2_driver_80035790.json'), impl_driver),
        'cancel': (load(VEC, 'vec_water2_cancel_80034C54.json'), impl_cancel),
        'healfull': (load(VEC, 'vec_water2_heal_full_80033274.json'), impl_heal_full),
    }
    for nm, (vecs, impl) in suites.items():
        nb = sum(1 for v in vecs if v.get('binary_only'))
        ok = sum(1 for v in vecs if run_vector(v, impl))
        okc = sum(1 for v in vecs if (not v.get('binary_only')) and run_vector(v, impl))
        print('%-9s %5d vectors, %4d binary_only, comparable %5d ; my model agrees on %5d of %5d (comparable %5d of %5d)' % (nm, len(vecs), nb, len(vecs) - nb, ok, len(vecs), okc, len(vecs) - nb))
    if VEC1:
        d1 = [v for v in load(VEC1, 'vec_water1_driver_80035790.json') if int(v['args'][0]) == 0x2E]
        c1 = load(VEC1, 'vec_cancel_water_80034C54.json')
        h1 = load(VEC1, 'vec_heal_full_80033274.json')
        for nm, vecs, impl in (('h4f1 driver 0x2E', d1, impl_driver), ('h4f1 cancel', c1, impl_cancel), ('h4f1 heal_full', h1, impl_heal_full)):
            nb = sum(1 for v in vecs if v.get('binary_only'))
            ok = sum(1 for v in vecs if run_vector(v, impl))
            okc = sum(1 for v in vecs if (not v.get('binary_only')) and run_vector(v, impl))
            print('%-17s %5d vectors, %4d binary_only ; my model agrees on %5d of %5d (comparable %5d of %5d)' % (nm, len(vecs), nb, ok, len(vecs), okc, len(vecs) - nb))
    # (suite, label, function to patch, from, to) ; EQUIVALENT in the label = declared equivalent
    muts = [
        ('driver', 'tables swapped (0x2E reads the water-1 table)', W.phase0, 'TABLE_WATER1 if item == 0x2D else TABLE_WATER2', 'TABLE_WATER2 if item == 0x2D else TABLE_WATER1'),
        ('driver', '0x2E reads the water-1 table (no table choice)', W.phase0, 'TABLE_WATER1 if item == 0x2D else TABLE_WATER2', 'TABLE_WATER1'),
        ('driver', 'table of the water 2 at +14 (second record first)', W.phase0, 'rec = base\n', 'rec = base + 14\n'),
        ('driver', 'spawn on tick <= counter', W.phase0, 'if tick == S.g(COUNTER):', 'if tick <= S.g(COUNTER):'),
        ('driver', 'spawn on tick >= counter - 1', W.phase0, 'if tick == S.g(COUNTER):', 'if tick + 1 >= S.g(COUNTER) and tick <= S.g(COUNTER):'),
        ('driver', 'phase 0 without the guard', W.phase0, '    if guard(S):\n        return 1\n    base =', '    base ='),
        ('driver', 'sentinel does not reset the heal counter', W.phase0, '    S.p(HEALCNT, 0)\n', '    pass\n'),
        ('driver', 'sentinel does not advance the phase', W.phase0, "    S.p(PHASE, (S.g(PHASE) + 1) & M)\n    return 0", "    return 0"),
        ('driver', 'phase 0 answers 1 at the sentinel', W.phase0, "    S.p(PHASE, (S.g(PHASE) + 1) & M)\n    return 0", "    S.p(PHASE, (S.g(PHASE) + 1) & M)\n    return 1"),
        ('driver', 'phase 1 chained after the sentinel', W.phase0, "    S.p(PHASE, (S.g(PHASE) + 1) & M)\n    return 0", "    S.p(PHASE, (S.g(PHASE) + 1) & M)\n    return phase1(S, item)"),
        ('driver', 'EQUIVALENT: the entry test of the table walk unsigned (the loop repeats the signed test and no record equals a negative counter)', W.phase0, 'if not s32(S.g(COUNTER)) < tick:', 'if not S.g(COUNTER) < tick:'),
        ('driver', 'both comparisons of the table walk unsigned (a negative counter scans past the sentinel)', W.phase0, 's32(S.g(COUNTER)) < tick', 'S.g(COUNTER) < tick'),
        ('driver', 'the table walk stops at five records (the sixth birth is lost)', W.phase0, "            rec += 14\n            tick = u16(rec)\n", "            rec += 14\n            tick = u16(rec) if rec < base + 14 * 5 else 0xFFFF\n"),
        ('driver', 'orb Z + 8 px -> + 128 px', W.birth, '+ 0x80000) & M, 0))', '+ 0x800000) & M, 0))'),
        ('driver', 'orb born in page 1', W.birth, "S.j.append(('spawn', HERO, 0, 0x13,", "S.j.append(('spawn', HERO, 1, 0x13,"),
        ('driver', 'orb sprite 18', W.birth, "S.j.append(('spawn', HERO, 0, 0x13,", "S.j.append(('spawn', HERO, 0, 0x12,"),
        ('driver', '+0x70 = 0xFE -> 0xFF', W.birth, 'S.p(orb + 0x70, 0xFE)', 'S.p(orb + 0x70, 0xFF)'),
        ('driver', '+0x280 = p3 x counter', W.birth, 'S.p(orb + 0x280, p3 & M)', 'S.p(orb + 0x280, mulw(p3, counter))'),
        ('driver', '+0x280 = p3 stored on 16 bits (sign lost)', W.birth, 'S.p(orb + 0x280, p3 & M)', 'S.p(orb + 0x280, p3 & 0xFFFF)'),
        ('driver', '+0x284 = 1 -> 0', W.birth, 'S.p(orb + 0x284, 1)', 'S.p(orb + 0x284, 0)'),
        ('driver', '+0x288 not cleared', W.birth, '    S.p(orb + 0x288, 0)\n', '    pass\n'),
        ('driver', 'angle: floor modulo instead of the C remainder', W.birth, 'quotient = (total + 255) >> 8 if total < 0 else total >> 8', 'quotient = total >> 8'),
        ('driver', 'angle: positive modulo (& 255)', W.birth, 'S.p(orb + 0x28C, remainder & M)', 'S.p(orb + 0x28C, total & 255)'),
        ('driver', 'angle: base + p3 (no counter)', W.birth, 'S.p(orb + 0x28C, remainder & M)', 'S.p(orb + 0x28C, (base_angle + p3) & M)'),
        ('driver', 'duration: dur only', W.birth, 'S.p(orb + 0x290, (duration - s32(counter)) & M)', 'S.p(orb + 0x290, duration & M)'),
        ('driver', 'p2 in the wrong word', W.birth, 'S.p(orb + 0x27C, p2 & M)', 'S.p(orb + 0x27C, p1 & M)'),
        ('driver', 'p0 and p1 swapped', W.birth, 'S.p(orb + 0x274, p0 & M)\n    S.p(orb + 0x278, p1 & M)', 'S.p(orb + 0x274, p1 & M)\n    S.p(orb + 0x278, p0 & M)'),
        ('driver', 'EQUIVALENT on the table of the executable (every p0 is positive): p0 read as unsigned 16 bits', W.birth, 'S.p(orb + 0x274, p0 & M)', 'S.p(orb + 0x274, p0 & 0xFFFF)'),
        ('driver', 'phase 1 without the guard', W.phase1, '    if guard(S):\n        return 1\n    n = ', '    n = '),
        ('driver', 'heal at 29', W.phase1, 'if n == 30:', 'if n == 29:'),
        ('driver', 'heal at >= 30', W.phase1, 'if n == 30:', 'if n >= 30:'),
        ('driver', 'water-2 sound 0x30 -> 0x31', W.phase1, "S.j.append(('sound', 0x30))", "S.j.append(('sound', 0x31))"),
        ('driver', 'water-2 sound missing', W.phase1, "            S.j.append(('sound', 0x30))\n", "            pass\n"),
        ('driver', 'water-2 sound played twice', W.phase1, "            S.j.append(('sound', 0x30))\n", "            S.j.append(('sound', 0x30))\n            S.j.append(('sound', 0x30))\n"),
        ('driver', 'water-2 heal missing (the sound only)', W.phase1, "            heal_full(S, HERO)\n", "            pass\n"),
        ('driver', 'water-2 heal applied to the first slot instead of the hero', W.phase1, "            heal_full(S, HERO)\n", "            heal_full(S, slot(1))\n"),
        ('driver', 'end of phase 1 at 59', W.phase1, 'if s32(S.g(HEALCNT)) < 60:', 'if s32(S.g(HEALCNT)) < 59:'),
        ('driver', 'end of phase 1 at 61', W.phase1, 'if s32(S.g(HEALCNT)) < 60:', 'if s32(S.g(HEALCNT)) < 61:'),
        ('driver', 'end of phase 1: animation 0x33', W.phase1, 'S.p(HERO + 0x88, 0x34)', 'S.p(HERO + 0x88, 0x33)'),
        ('driver', 'end of phase 1 does not advance the phase', W.phase1, '    S.p(HERO + 0x88, 0x34)\n    S.p(PHASE, (S.g(PHASE) + 1) & M)\n', '    S.p(HERO + 0x88, 0x34)\n'),
        ('driver', 'phase 2 waits for 0x33', W.phase2, 'S.g(HERO + 0x88) == 0x34', 'S.g(HERO + 0x88) == 0x33'),
        ('driver', 'phase 2: loop exclusive of the last slot', W.phase2, 'if count < i:', 'if count <= i:'),
        ('driver', 'phase 2: type 0x14', W.phase2, 'S.g(e + 0x68) == 0x13', 'S.g(e + 0x68) == 0x14'),
        ('driver', 'phase 2: duration >= 0', W.phase2, 's32(S.g(e + 0x290)) > 0', 's32(S.g(e + 0x290)) >= 0'),
        ('driver', 'phase 2: duration unsigned', W.phase2, 's32(S.g(e + 0x290)) > 0', 'S.g(e + 0x290) > 0'),
        ('driver', 'phase 2: status 2 required', W.phase2, 'S.g(e + 0x68) == 0x13 and', 'S.g(e + 0x68) == 0x13 and S.g(e + 0x10) == 2 and'),
        ('driver', 'phase 2: empty table answers 0', W.phase2, '    if count <= 0:\n        return 1\n', '    if count <= 0:\n        return 0\n'),
        ('driver', 'phase 2: sweep starts at the slot 2', W.phase2, '    i = 1\n    while True:\n        e = slot(i)\n        if S.g(e + 0x68) == 0x13 and s32', '    i = 2\n    while True:\n        e = slot(i)\n        if S.g(e + 0x68) == 0x13 and s32'),
        ('driver', 'dispatch: phase 3 treated as phase 2', W.driver, 'if phase == 2:', 'if phase >= 2:'),
        ('driver', 'guard accepts 0x34', W.guard, 'in_cast = ((anim - 0x32) & M) < 2', 'in_cast = ((anim - 0x32) & M) < 3'),
        ('driver', 'guard ignores slope 4', W.guard, 'if slope == 4 or not in_cast:', 'if not in_cast:'),
        ('driver', 'guard accepts only 0x33', W.guard, 'in_cast = ((anim - 0x32) & M) < 2', 'in_cast = anim == 0x33'),
        ('driver', 'guard does not answer 1', W.guard, '        cancel_general(S)\n        return 1\n    return 0', '        cancel_general(S)\n        return 0\n    return 0'),
        ('driver', 'general cancel: the item 0x2E is not the water cancel', W.cancel_general, 'if target == WATER_CANCEL_ENTRY:', 'if target == WATER_CANCEL_ENTRY and item == 0x2D:'),
        ('driver', 'general cancel does not free the item', W.cancel_general, '    S.p(INUSE, 0)\n', '    pass\n'),
        ('cancel', 'status 3 orbs also cancelled', W.cancel_water, 'S.g(e + 0x10) == 2', 'S.g(e + 0x10) in (2, 3)'),
        ('cancel', 'effect id 26 -> 25', W.cancel_water, "('effect', 0, 0x1A, 0,", "('effect', 0, 0x19, 0,"),
        ('cancel', 'effect variant 0 -> 2', W.cancel_water, "('effect', 0, 0x1A, 0,", "('effect', 0, 0x1A, 2,"),
        ('cancel', 'type 19 -> 20', W.cancel_water, 'S.g(e + 0x68) == 0x13', 'S.g(e + 0x68) == 0x14'),
        ('cancel', 'loop exclusive of the last slot', W.cancel_water, 'if s32(S.g(COUNT)) < i:', 'if s32(S.g(COUNT)) <= i:'),
        ('cancel', 'orb not destroyed', W.cancel_water, '            destroy_nofx(S, e)\n', '            pass\n'),
        ('cancel', 'effect at the position after the destruction (Z + 1)', W.cancel_water, "S.j.append(('effect', 0, 0x1A, 0, S.g(e + 0x114), S.g(e + 0x118), S.g(e + 0x11C)))", "S.j.append(('effect', 0, 0x1A, 0, S.g(e + 0x114), S.g(e + 0x118), S.g(e + 0x11C) + 1))"),
        ('cancel', 'no effect for the orb', W.cancel_water, "            S.j.append(('effect', 0, 0x1A, 0, S.g(e + 0x114), S.g(e + 0x118), S.g(e + 0x11C)))\n            S.eff()\n", "            pass\n"),
        ('cancel', 'EQUIVALENT: the count is read once, not at every turn', W.cancel_water, 'if s32(S.g(COUNT)) < i:', 'if count0 < i:'),
        ('cancel', 'empty table (count 0) still scans slot 1', W.cancel_water, '    if s32(S.g(COUNT)) <= 0:\n        return\n', '    if s32(S.g(COUNT)) < 0:\n        return\n'),
        ('cancel', 'destroy: status 3 instead of 4', W.destroy_nofx, 'S.p(e + 0x10, 4)', 'S.p(e + 0x10, 3)'),
        ('cancel', 'destroy: trigger not set to -1', W.destroy_nofx, '    S.p(e + 0x228, M)\n', '    pass\n'),
        ('healfull', 'Hp = HpMax - 1', W.heal_full, 'S.p(a0 + 0x14, S.g(a0 + 0x18))', 'S.p(a0 + 0x14, (S.g(a0 + 0x18) - 1) & M)'),
        ('healfull', 'Hp = min(HpMax, Hp + 10) (a partial heal)', W.heal_full, 'S.p(a0 + 0x14, S.g(a0 + 0x18))', 'S.p(a0 + 0x14, min(s32(S.g(a0 + 0x18)), s32(S.g(a0 + 0x14)) + 10) & M)'),
        ('healfull', 'Hp not written', W.heal_full, 'S.p(a0 + 0x14, S.g(a0 + 0x18))\n', 'pass\n'),
        ('healfull', 'seven rings', W.heal_full, 'for ring in range(8):', 'for ring in range(7):'),
        ('healfull', 'nine rings', W.heal_full, 'for ring in range(8):', 'for ring in range(9):'),
        ('healfull', 'ring force index (8 + 4k) -> (4k)', W.heal_full, 'fly = (8 + 4 * ring) & 31', 'fly = (4 * ring) & 31'),
        ('healfull', 'ring offset index 4k -> 2k', W.heal_full, 'dx = E.s16(DIRX + 2 * (4 * ring))', 'dx = E.s16(DIRX + 2 * (2 * ring))'),
        ('healfull', 'ring Z + 0x100000 (the small heal)', W.heal_full, '+ 0x80000) & M))', '+ 0x100000) & M))'),
        ('healfull', 'ring animation 2', W.heal_full, "S.j.append(('effect', 0, 14, 0,", "S.j.append(('effect', 0, 14, 2,"),
        ('healfull', 'effect id 15', W.heal_full, "S.j.append(('effect', 0, 14, 0,", "S.j.append(('effect', 0, 15, 0,"),
        ('healfull', 'ring shift 11 -> 10', W.heal_full, '(dx << 11)', '(dx << 10)'),
        ('healfull', 'Y offset uses the X table', W.heal_full, 'dy = E.s16(DIRY + 2 * (4 * ring))', 'dy = E.s16(DIRX + 2 * (4 * ring))'),
        ('healfull', 'force factor 448 -> 512', W.heal_full, 'mulw(E.s16(DIRX + 2 * fly), 448)', 'mulw(E.s16(DIRX + 2 * fly), 512)'),
        ('healfull', 'Z force 0x30000 -> 0x20000', W.heal_full, 'S.p(fx + 0x5C, 0x30000)', 'S.p(fx + 0x5C, 0x20000)'),
        ('healfull', 'writes on a refused effect (null pointer)', W.heal_full, '        if fx != 0:\n', '        if True:\n'),
        ('healfull', 'one draw per ring (the sparks)', W.heal_full, "            S.p(fx + 0x5C, 0x30000)\n", "            S.p(fx + 0x5C, 0x30000)\n            S.p(0x80098708, 1)\n"),
        ('healfull', 'EQUIVALENT on the comparable domain: the rings are made at the entity healed, not at the hero', W.heal_full, "S.j.append(('effect', 0, 14, 0, S.g(HERO + 0x114), S.g(HERO + 0x118), (S.g(HERO + 0x11C) + 0x80000) & M))", "S.j.append(('effect', 0, 14, 0, S.g(a0 + 0x114), S.g(a0 + 0x118), (S.g(a0 + 0x11C) + 0x80000) & M))"),
    ]
    killed_all = True
    nkilled = 0
    n_equiv = 0
    killers_by = {}
    for suite, label, fn, a, b in muts:
        vecs, impl = suites[suite]
        if 'count0' in b:
            # the count read once: the mutation needs a local, patched in by hand
            newfn = patched(fn, '    i = 1\n    while True:', '    count0 = s32(S.g(COUNT))\n    i = 1\n    while True:')
            src = None
            import inspect
            src = inspect.getsource(fn).replace(a, b).replace('    i = 1\n    while True:', '    count0 = s32(S.g(COUNT))\n    i = 1\n    while True:')
            ns = dict(W.__dict__)
            exec(src, ns)
            newfn = ns[fn.__name__]
        else:
            newfn = patched(fn, a, b)
        old = getattr(W, fn.__name__)
        setattr(W, fn.__name__, newfn)
        comparable = [v for v in vecs if not v.get('binary_only')]
        try:
            killers = [v['id'] for v in comparable if not run_vector(v, impl)]
        finally:
            setattr(W, fn.__name__, old)
        eq = label.startswith('EQUIVALENT')
        print('%-9s %-86s killed by %5d of %d comparable vectors%s' % (suite, label, len(killers), len(comparable), '' if killers or eq else '   *** SURVIVES'))
        if eq:
            n_equiv += 1
            if killers:
                print('   (declared equivalent but killed: the declaration is WRONG)')
            continue
        if killers:
            nkilled += 1
        else:
            killed_all = False
    print('MUTANTS: %d killed of %d non-equivalent (%d declared equivalent)' % (nkilled, len(muts) - n_equiv, n_equiv))
    print('ALL NON-EQUIVALENT MUTANTS KILLED' if killed_all else 'SOME MUTANT SURVIVES (see the *** lines)')


if __name__ == '__main__':
    main()
