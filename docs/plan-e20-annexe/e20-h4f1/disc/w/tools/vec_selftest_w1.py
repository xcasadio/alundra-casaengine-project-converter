"""vec_selftest_w1.py - h4f1 discovery (read-only): the SELF-CONTAINED use of the water-1 vector files, the way a C# adapter will use them: load "reads" into a sparse memory (nothing else is readable), run MY model (w1model.py)
on it, compare its writes / journal / return with the recorded ones.  Used (a) to show the vectors are complete for the models (0 mismatch with the right model), (b) to run MUTANTS of the models against the vectors (every
mutant must be killed by at least one vector; the number of killing vectors is printed): the proof that the vectors are not vacuous, and the kill rate of the mutants.  Derived from vec_selftest.py (h4d2).
usage: python -B vec_selftest_w1.py VECDIR"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import f1model as F1
import w1model as W

M = 0xFFFFFFFF
VEC = sys.argv[1]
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
        self.query_calls = []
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
    except (RecursionError, IndexError, KeyError, NotImplementedError):
        return False
    if v.o != real_bytes(vec):
        return False
    if ret is not None and (ret & M) != (vec['ret'] & M):
        return False
    if [tuple(x) for x in v.j] != norm_real(vec.get('journal', [])):
        return False
    return True


_dirto_machine = None


def real_dirto(dx, dy):
    global _dirto_machine
    if _dirto_machine is None:
        sys.path.insert(0, os.path.join(HERE, '..', 'vech'))
        import vtrace as V
        _dirto_machine = V.TM()
    return _dirto_machine.call(0x8002E814, dx & M, dy & M) & M


def impl_driver(view, vec):
    sr = {int(k): v for k, v in vec.get('stub_spawn_ret', {}).items()}
    return W.driver(view, int(vec['args'][0]), lambda t: sr.get(t, 0))


def impl_cancel(view, vec):
    W.cancel_water(view)


def impl_heal(view, vec):
    W.heal_water(view, int(vec['args'][0]))


def impl_heal_full(view, vec):
    W.heal_full(view, int(vec['args'][0]))


def impl_c75(view, vec, mode='binary'):
    W.c75(view, int(vec['args'][0]), real_dirto, mode=mode)


def load(name):
    return json.load(open(os.path.join(VEC, name)))['vectors']


def patched(fn, src_from, src_to):
    """build a mutated copy of a model function by replacing a source text (text mutation of w1model.py)"""
    import inspect
    src = inspect.getsource(fn)
    if src_from not in src:
        raise ValueError('mutation site not found: ' + src_from + ' in ' + fn.__name__)
    ns = dict(W.__dict__)
    exec(src.replace(src_from, src_to), ns)
    return ns[fn.__name__]


def main():
    suites = {
        'driver': (load('vec_water1_driver_80035790.json'), impl_driver),
        'cancel': (load('vec_cancel_water_80034C54.json'), impl_cancel),
        'heal': (load('vec_heal_water_80032F84.json'), impl_heal),
        'healfull': (load('vec_heal_full_80033274.json'), impl_heal_full),
        'c75': (load('vec_c75_8007BD8C.json'), impl_c75),
    }
    for nm, (vecs, impl) in suites.items():
        print('%-8s binary_only vectors: %d of %d' % (nm, sum(1 for v in vecs if v.get('binary_only')), len(vecs)))
        ok = sum(1 for v in vecs if run_vector(v, impl))
        print('%-8s right model: %d/%d vectors agree' % (nm, ok, len(vecs)))
    # (suite, label, function to patch, from, to)
    muts = [
        ('driver', 'items swapped (eau 1 reads the eau 2 table)', W.driver, 'TAB_EAU1 if item == 0x2D else TAB_EAU2', 'TAB_EAU2 if item == 0x2D else TAB_EAU1'),
        ('driver', 'spawn on tick <= counter', W.driver, 'if tick == S.g(COUNTER):', 'if tick <= S.g(COUNTER):'),
        ('driver', 'phase 0 without the guard', W.driver, '        if guard(S):\n            return 1\n        tbl', '        tbl'),
        ('driver', 'sentinel does not reset the heal counter', W.driver, '        S.p(HEAL, 0)\n', '        pass\n'),
        ('driver', 'sentinel does not advance the phase', W.driver, "        S.p(PHASE, (S.g(PHASE) + 1) & M)\n        return 0\n    if ph == 2:", "        return 0\n    if ph == 2:"),
        ('driver', 'orb Z + 8 px -> + 128 px (the decompilation)', W._spawn_orb, '+ 0x80000) & M, 0))', '+ 0x800000) & M, 0))'),
        ('driver', 'orb born in page 1 (a1)', W._spawn_orb, "S.j.append(('spawn', HERO, 0, 0x13,", "S.j.append(('spawn', HERO, 1, 0x13,"),
        ('driver', 'orb sprite 18', W._spawn_orb, "S.j.append(('spawn', HERO, 0, 0x13,", "S.j.append(('spawn', HERO, 0, 0x12,"),
        ('driver', '+0x70 = 0xFE -> 0xFF', W._spawn_orb, 'S.p(q + 0x70, 0xFE)', 'S.p(q + 0x70, 0xFF)'),
        ('driver', '+0x280 = p3 x counter (the decompilation)', W._spawn_orb, 'S.p(q + 0x280, p3 & M)', 'S.p(q + 0x280, mul_lo(p3, counter))'),
        ('driver', '+0x284 = 1 -> 0', W._spawn_orb, 'S.p(q + 0x284, 1)', 'S.p(q + 0x284, 0)'),
        ('driver', '+0x288 not cleared', W._spawn_orb, '    S.p(q + 0x288, 0)\n', '    pass\n'),
        ('driver', 'angle: floor modulo instead of the C remainder', W._spawn_orb, 'adj = v if v >= 0 else v + 255', 'adj = v'),
        ('driver', 'angle: base + p3 (no counter)', W._spawn_orb, 'S.p(q + 0x28C, (v - ((adj >> 8) << 8)) & M)', 'S.p(q + 0x28C, (base + p3) & M)'),
        ('driver', 'duration: dur only', W._spawn_orb, 'S.p(q + 0x290, (dur - s32(counter)) & M)', 'S.p(q + 0x290, dur & M)'),
        ('driver', 'p2 in the wrong word (+0x278)', W._spawn_orb, 'S.p(q + 0x27C, p2 & M)', 'S.p(q + 0x27C, p1 & M)'),
        ('driver', 'phase 1 without the guard', W._phase1, '    if guard(S):\n        return 1\n    h = ', '    h = '),
        ('driver', 'heal at 29', W._phase1, 'if h == 30:', 'if h == 29:'),
        ('driver', 'heal at >= 30', W._phase1, 'if h == 30:', 'if h >= 30:'),
        ('driver', 'water-1 sound 0x31 -> 0x30', W._phase1, "S.j.append(('sound', 0x31))", "S.j.append(('sound', 0x30))"),
        ('driver', 'end of phase 1 at 59', W._phase1, 'if s32(S.g(HEAL)) < 0x3C:', 'if s32(S.g(HEAL)) < 0x3B:'),
        ('driver', 'end of phase 1 at 61', W._phase1, 'if s32(S.g(HEAL)) < 0x3C:', 'if s32(S.g(HEAL)) < 0x3D:'),
        ('driver', 'end of phase 1: animation 0x33', W._phase1, 'S.p(HERO + 0x88, 0x34)', 'S.p(HERO + 0x88, 0x33)'),
        ('driver', 'phase 2 waits for 0x33', W._phase2, 'S.g(HERO + 0x88) == 0x34', 'S.g(HERO + 0x88) == 0x33'),
        ('driver', 'phase 2: loop exclusive of the last slot', W._phase2, 'if count < i:', 'if count <= i:'),
        ('driver', 'phase 2: type 0x14', W._phase2, 'S.g(e + 0x68) == 0x13', 'S.g(e + 0x68) == 0x14'),
        ('driver', 'phase 2: duration >= 0', W._phase2, 's32(S.g(e + 0x290)) > 0', 's32(S.g(e + 0x290)) >= 0'),
        ('driver', 'phase 2: status 2 required', W._phase2, 'S.g(e + 0x68) == 0x13 and', 'S.g(e + 0x68) == 0x13 and S.g(e + 0x10) == 2 and'),
        ('driver', 'phase 2: empty table answers 0', W._phase2, '    if count <= 0:\n        return 1\n', '    if count <= 0:\n        return 0\n'),
        ('driver', 'guard accepts 0x34', W.guard, '((anim - 0x32) & M) >= 2', '((anim - 0x32) & M) >= 3'),
        ('driver', 'guard ignores slope 4', W.guard, 'if slope == 4 or', 'if False or'),
        ('driver', 'phase 1 chained after phase 0 (no)', W.driver, "        S.p(PHASE, (S.g(PHASE) + 1) & M)\n        return 0\n    if ph == 2:", "        S.p(PHASE, (S.g(PHASE) + 1) & M)\n        return _phase1(S, item)\n    if ph == 2:"),
        ('cancel', 'status 3 orbs also cancelled', W.cancel_water, 'S.g(e + 0x10) == 2', 'S.g(e + 0x10) in (2, 3)'),
        ('cancel', 'effect id 26 -> 25', W.cancel_water, "('effect', 0, 0x1A, 0,", "('effect', 0, 0x19, 0,"),
        ('cancel', 'effect variant 0 -> 2', W.cancel_water, "('effect', 0, 0x1A, 0,", "('effect', 0, 0x1A, 2,"),
        ('cancel', 'type 19 -> 20', W.cancel_water, 'S.g(e + 0x68) == 0x13', 'S.g(e + 0x68) == 0x14'),
        ('cancel', 'loop exclusive of the last slot', W.cancel_water, 'if count < i:', 'if count <= i:'),
        ('cancel', 'orb not destroyed', W.cancel_water, '            destroy_nofx(S, e)\n', '            pass\n'),
        ('cancel', 'effect after the destruction (position read late)', W.cancel_water, "            S.j.append(('effect', 0, 0x1A, 0, S.g(e + 0x114), S.g(e + 0x118), S.g(e + 0x11C)))\n            S.eff()\n            destroy_nofx(S, e)", "            destroy_nofx(S, e)\n            S.j.append(('effect', 0, 0x1A, 0, S.g(e + 0x114), S.g(e + 0x118), S.g(e + 0x11C) + 1))\n            S.eff()"),
        ('heal', 'minimum 5 -> 4', W.heal_water, 'if half < 5:\n        half = 5', 'if half < 4:\n        half = 4'),
        ('heal', 'half -> quarter', W.heal_water, '& M) >> 1', '& M) >> 2'),
        ('heal', 'no cap at HpMax', W.heal_water, 'if s32(hpmax) < s32(new):', 'if False:'),
        ('heal', 'cap compared unsigned', W.heal_water, 'if s32(hpmax) < s32(new):', 'if hpmax < new:'),
        ('heal', 'three sparks', W.heal_water, 'for _ in range(4):', 'for _ in range(3):'),
        ('heal', 'sparks at the entity healed, not the hero', W.heal_water, "S.g(HERO + 0x114), S.g(HERO + 0x118), (S.g(HERO + 0x11C) + 0x100000) & M)", "S.g(a0 + 0x114), S.g(a0 + 0x118), (S.g(a0 + 0x11C) + 0x100000) & M)"),
        ('heal', 'draws swapped (X from the second)', W.heal_water, "S.p(t1 + 0x54, (hi_unsigned(r1, 0x20001) + 0xFFFF0000) & M)\n            S.p(t1 + 0x58, (hi_unsigned(r2, 0x30001) + 0xFFFE8000) & M)", "S.p(t1 + 0x54, (hi_unsigned(r2, 0x20001) + 0xFFFF0000) & M)\n            S.p(t1 + 0x58, (hi_unsigned(r1, 0x30001) + 0xFFFE8000) & M)"),
        ('heal', 'scale 0x20001 -> 0x20000', W.heal_water, 'hi_unsigned(r1, 0x20001)', 'hi_unsigned(r1, 0x20000)'),
        ('heal', 'draws even when the effect is not created', W.heal_water, '        if t1:\n', '        if True:\n'),
        ('heal', 'one draw only', W.heal_water, "            r2 = lcg(r1)\n            S.p(RNG, r2)", "            r2 = r1\n            S.p(RNG, r2)"),
        ('heal', 'Z force +0x5C = 0x30000', W.heal_water, 'S.p(t1 + 0x5C, 0x20000)', 'S.p(t1 + 0x5C, 0x30000)'),
        ('healfull', 'Hp = HpMax - 1', W.heal_full, 'S.p(a0 + 0x14, S.g(a0 + 0x18))', 'S.p(a0 + 0x14, (S.g(a0 + 0x18) - 1) & M)'),
        ('healfull', 'seven rings', W.heal_full, 'for k in range(8):', 'for k in range(7):'),
        ('healfull', 'ring force index (8 + 4k) -> (4k)', W.heal_full, 'idx = (8 + 4 * k) & 31', 'idx = (4 * k) & 31'),
        ('healfull', 'ring Z + 0x100000 (the small heal)', W.heal_full, '+ 0x80000) & M)', '+ 0x100000) & M)'),
        ('c75', 'Circle test 0x20 -> 0x10', W.c75, '& 0x20 == 0', '& 0x10 == 0'),
        ('c75', 'duration decremented even when Circle held', W.c75, '    if hold & 0x20 == 0:\n        S.p(e + 0x290, (S.g(e + 0x290) - 1) & M)', '    if True:\n        S.p(e + 0x290, (S.g(e + 0x290) - 1) & M)'),
        ('c75', 'fast growth 64 -> 32', W.c75, '<< 6)', '<< 5)'),
        ('c75', 'growth test r < p0 -> r < p1', W.c75, "((1 if r < p0 else 0) << 6)", "((1 if r < s32(S.g(e + 0x278)) else 0) << 6)"),
        ('c75', 'approach / return swapped', W.c75, 'if tgt < r:', 'if tgt > r:'),
        ('c75', 'no mode flip at the snap', W.c75, '            S.p(e + 0x284, (md ^ 1) & M)\n', '            pass\n'),
        ('c75', 'no snap at the target', W.c75, '            r = tgt\n', '            pass\n'),
        ('c75', 'angle step ignores p3 (+0x280)', W.c75, 'ang = (S.g(e + 0x28C) + S.g(e + 0x280)) & 0xFF', 'ang = (S.g(e + 0x28C) + 7) & 0xFF'),
        ('c75', 'angle mask 0xFF -> 0x7F', W.c75, 'S.g(e + 0x280)) & 0xFF', 'S.g(e + 0x280)) & 0x7F'),
        ('c75', 'sin and cos swapped', W.c75, 's_r = mul_lo(sin_tab(ang), r)\n        c_r = mul_lo(cos_tab(ang), r)', 's_r = mul_lo(cos_tab(ang), r)\n        c_r = mul_lo(sin_tab(ang), r)'),
        ('c75', 'circle: Y factor 3 (the decompilation)', W.c75, "py = (S.g(HERO + 0x118) + ((c_r << 1) & M) + S.g(HERO + 0xC8)", "py = (S.g(HERO + 0x118) + (((c_r << 1) + c_r) & M) + S.g(HERO + 0xC8)"),
        ('c75', 'ellipse: X factor 2', W.c75, "px = (S.g(HERO + 0x114) + ((s_r << 1) + s_r)", "px = (S.g(HERO + 0x114) + (s_r << 1)"),
        ('c75', 'push without the hero force X', W.c75, "+ S.g(HERO + 0xC4) - S.g(e + 0x114)) & M", "- S.g(e + 0x114)) & M"),
        ('c75', 'push without the hero force Y', W.c75, "+ S.g(HERO + 0xC8) - S.g(e + 0x118)) & M", "- S.g(e + 0x118)) & M"),
        ('c75', 'orbit Z force + 0x100000', W.c75, "+ 0x80000) & M)\n        return", "+ 0x100000) & M)\n        return"),
        ('c75', 'orbit does not write the radius', W.c75, '        S.p(e + 0x288, r & M)\n', '        pass\n'),
        ('c75', 'release also in flight (dur <= 0)', W.c75, '    if dur == 0:\n        atk', '    if dur <= 0:\n        atk'),
        ('c75', 'query mask ClassA -> 5', W.c75, 'query(S, e, 1, attr, mode)', 'query(S, e, 5, attr, mode)'),
        ('c75', 'attack type & 0xF -> & 0x7', W.c75, 'S.b(atk) & 0xF', 'S.b(atk) & 0x7'),
        ('c75', 'range 0x3840 -> 0x3841', W.c75, 'S.g(KEYS)) < 0x3840', 'S.g(KEYS)) < 0x3841'),
        ('c75', 'range 0x3840 -> 0x383F (EQUIVALENT: 14399 = 3 mod 4 is no sum of two squares)', W.c75, 'S.g(KEYS)) < 0x3840', 'S.g(KEYS)) < 0x383F'),
        ('c75', 'range compared unsigned', W.c75, 'if s32(S.g(KEYS)) < 0x3840:', 'if S.g(KEYS) < 0x3840:'),
        ('c75', 'aims at the last result', W.c75, 'tp = S.g(PTRS)', 'tp = S.g(PTRS + 4 * (n - 1))'),
        ('c75', 'random direction draw 32 -> 16', W.c75, 'draw(S, 0x20)', 'draw(S, 0x10)'),
        ('c75', 'flags |= 0x2030 (no gravity)', W.c75, '| 0x2130)', '| 0x2030)'),
        ('c75', 'flags not written', W.c75, "        S.p(e + 0x6C, (S.g(e + 0x6C) | 0x2130) & M)\n", "        pass\n"),
        ('c75', 'release ForceZ 0xA0000 -> 0x80000', W.c75, 'S.p(e + 0xB8, 0xA0000)', 'S.p(e + 0xB8, 0x80000)'),
        ('c75', 'flight speed X << 8 -> << 7', W.c75, '<< 8) & M)\n        S.p(e + 0x6C', '<< 7) & M)\n        S.p(e + 0x6C'),
        ('c75', 'flight speed Y << 8 -> << 7', W.c75, 'E.s16(DIRY + 2 * d) << 8)', 'E.s16(DIRY + 2 * d) << 7)'),
        ('c75', 'X and Y tables swapped', W.c75, 'S.p(e + 0x274, (E.s16(DIRX + 2 * d) << 8) & M)', 'S.p(e + 0x274, (E.s16(DIRY + 2 * d) << 8) & M)'),
        ('c75', 'flight does not copy the speed to the push', W.c75, "    S.p(e + 0xCC, S.g(e + 0x274))\n    S.p(e + 0xD0, S.g(e + 0x278))", "    S.p(e + 0xCC, 0)\n    S.p(e + 0xD0, 0)"),
        ('c75', 'the release does not push in the same tick', W.c75, "        S.p(e + 0x278, (E.s16(DIRY + 2 * d) << 8) & M)\n    S.p(e + 0xCC", "        S.p(e + 0x278, (E.s16(DIRY + 2 * d) << 8) & M)\n        return\n    S.p(e + 0xCC"),
    ]
    killed_all = True
    nkilled = 0
    for suite, label, fn, a, b in muts:
        vecs, impl = suites[suite]
        newfn = patched(fn, a, b)
        old = getattr(W, fn.__name__)
        setattr(W, fn.__name__, newfn)
        comparable = [v for v in vecs if not v.get('binary_only')]          # a C# adapter replays the comparable vectors only
        try:
            killers = [v['id'] for v in comparable if not run_vector(v, impl)]
        finally:
            setattr(W, fn.__name__, old)
        print('%-8s %-52s killed by %4d of %d comparable vectors%s' % (suite, label, len(killers), len(comparable), '' if killers else '   *** SURVIVES'))
        if killers:
            nkilled += 1
        else:
            killed_all = False
    print('MUTANTS: %d killed of %d' % (nkilled, len(muts)))
    # the corrected mode (inclusive bound, sort from 2) versus the binary on the C75 vectors
    vecs = [v for v in suites['c75'][0] if not v.get('binary_only')]
    diff = [v for v in vecs if not run_vector(v, lambda view, vec: W.c75(view, int(vec['args'][0]), real_dirto, mode='corrected'))]
    rel = [v for v in vecs if v.get('kind') in ('release', 'release-range')]
    print('corrected mode (inclusive bound + sort from 2) differs from the binary on %d of %d C75 vectors (%d of %d release vectors)' % (len(diff), len(vecs), len([v for v in diff if v.get('kind') in ('release', 'release-range')]), len(rel)))
    print('ALL MUTANTS KILLED (but the declared equivalent)' if killed_all else 'SOME MUTANT SURVIVES (see the *** lines; the 0x383F one is a declared equivalent)')


if __name__ == '__main__':
    main()
