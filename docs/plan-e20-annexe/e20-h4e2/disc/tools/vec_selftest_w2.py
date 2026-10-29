"""vec_selftest_w2.py - h4e2 discovery (read-only): the SELF-CONTAINED use of the vector files, the way a C# adapter will use them: load "reads" into a sparse memory (nothing else is readable), run MY model (w2model.py) on it,
compare its writes / journal / return with the recorded ones.  Used (a) to show the vectors are complete for the models (0 mismatch with the right model) and (b) to run MUTANTS of the models against the vectors (every mutant must
be killed by at least one vector; the number of killing vectors is printed): the proof that the vectors are not vacuous.  Also prints how many vectors tell the `corrected` mode (inclusive bound, sort from 2) from the binary.
Adapted from vec_selftest.py (h4d2).   usage: python -B vec_selftest_w2.py VECDIR"""
import json
import os
import sys
import inspect

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import w2model as F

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
        k, a = j[1], list(j[2])
        if k == 'spawn_39F58':
            out.append(('spawn',) + tuple(a[0:7]))
        elif k == 'effect_3BDD8':
            out.append(('effect',) + tuple(a[0:6]))
    return out


def run_vector(name, vec, impl):
    v = SView(vec)
    try:
        ret = impl(v, vec)
    except Unlisted:
        return False
    except (RecursionError, IndexError, KeyError, NotImplementedError):
        return False
    if v.o != real_bytes(vec):
        return False
    if ret is not None and 'ret' in vec and (ret & M) != (vec['ret'] & M):
        return False
    if [tuple(x) for x in v.j] != norm_real(vec.get('journal', [])):
        return False
    return True


def impl_driver(view, vec, mode='binary'):
    sr = {int(k): v for k, v in vec.get('stub_spawn_ret', {}).items()}
    er = list(vec.get('stub_effect_ret', []))
    return F.driver(view, lambda t: sr.get(t, 0), lambda: er.pop(0) if er else EFFECT_RET)


def impl_cancel(view, vec, mode='binary'):
    er = list(vec.get('stub_effect_ret', []))
    F.cancel_wind2(view, lambda: er.pop(0) if er else EFFECT_RET)


def impl_c65(view, vec, mode='binary'):
    F.c65(view, int(vec['args'][0]), mode=mode, dirfn=F.dirto)


def load(name):
    return json.load(open(os.path.join(VEC, name)))['vectors']


def patched(fn, src_from, src_to):
    src = inspect.getsource(fn)
    if src_from not in src:
        raise ValueError('mutation site not found: ' + src_from)
    ns = dict(F.__dict__)
    exec(src.replace(src_from, src_to), ns)
    return ns[fn.__name__], ns


def main():
    suites = {
        'driver': (load('vec_wind2_driver_80036218.json'), impl_driver),
        'cancel': (load('vec_cancel_wind2_80034EC4.json'), impl_cancel),
        'c65': (load('vec_c65_8007AF20.json'), impl_c65),
    }
    for nm, (vecs, impl) in suites.items():
        ok = sum(1 for v in vecs if run_vector(nm, v, impl))
        print('%-7s right model: %d/%d vectors agree' % (nm, ok, len(vecs)))
    D, C = F.driver, F.cancel_wind2
    muts = [
        # ---- the driver, the guard, the general cancel
        ('driver', 'phase 0 chains into phase 1 in the same tick', D, "        return 0                                         # no passage in the phase 1 in the same tick", "        pass"),
        ('driver', 'sprite type 24 -> 23', D, "spawn_ret(0x18)", "spawn_ret(0x17)"),
        ('driver', 'spawn journal type 24 -> 23', D, "('spawn', HERO, 0, 0x18,", "('spawn', HERO, 0, 0x17,"),
        ('driver', 'spawn journal direction 0 -> 1', D, "S.g(HERO + 0x11C), 0))", "S.g(HERO + 0x11C), 1))"),
        ('driver', 'spawn journal Z + 16 px', D, "S.g(HERO + 0x118), S.g(HERO + 0x11C), 0))", "S.g(HERO + 0x118), (S.g(HERO + 0x11C) + 0x100000) & M, 0))"),
        ('driver', 'null birth keeps going (answer 0)', D, "        if p == 0:\n            return 1\n", "        if p == 0:\n            return 0\n"),
        ('driver', 'pointer not stored when null', D, "        S.p(PTR, p)\n        if p == 0:\n            return 1\n", "        if p == 0:\n            return 1\n        S.p(PTR, p)\n"),
        ('driver', 'identity read from +0 instead of +4', D, "ident = S.g(p + 4)", "ident = S.g(p)"),
        ('driver', 'identity ignored', D, "if S.g(p + 4) != S.g(IDENT):", "if False:"),
        ('driver', 'identity compared for equality', D, "if S.g(p + 4) != S.g(IDENT):", "if S.g(p + 4) == S.g(IDENT):"),
        ('driver', 'death -> anim 0x33', D, "S.p(HERO + 0x88, 0x34)", "S.p(HERO + 0x88, 0x33)"),
        ('driver', 'death does not advance the phase', D, "        S.p(HERO + 0x88, 0x34)\n        S.p(PHASE, (S.g(PHASE) + 1) & M)", "        S.p(HERO + 0x88, 0x34)"),
        ('driver', 'birth does not advance the phase', D, "        S.p(IDENT, ident)\n        S.p(PHASE, (S.g(PHASE) + 1) & M)", "        S.p(IDENT, ident)"),
        ('driver', 'phase 1 without the guard', D, "    # phase 1\n    if guard(S, effect_ret):\n        return 1\n", "    # phase 1\n"),
        ('driver', 'phase 0 without the guard', D, "    elif ph == 0:\n        if guard(S, effect_ret):\n            return 1\n", "    elif ph == 0:\n"),
        ('driver', 'phase 2 waits for 0x33', D, "return 0 if S.g(HERO + 0x88) == 0x34 else 1", "return 0 if S.g(HERO + 0x88) == 0x33 else 1"),
        ('driver', 'phase 2 with the guard', D, "    elif ph == 2:\n        return 0 if", "    elif ph == 2:\n        if guard(S, effect_ret):\n            return 1\n        return 0 if"),
        ('driver', 'phase 0 gate 0x33 -> 0x32', D, "if S.g(HERO + 0x88) != 0x33:", "if S.g(HERO + 0x88) != 0x32:"),
        ('driver', 'phase 0 without the 0x33 gate', D, "        if S.g(HERO + 0x88) != 0x33:\n            return 0\n", ""),
        ('driver', 'other phase answers 1', D, "    else:\n        return 0\n    # phase 1", "    else:\n        return 1\n    # phase 1"),
        ('driver', 'guard accepts 0x34', F.guard, "((anim - 0x32) & M) >= 2", "((anim - 0x32) & M) >= 3"),
        ('driver', 'guard refuses 0x32', F.guard, "((anim - 0x32) & M) >= 2", "((anim - 0x33) & M) >= 1"),
        ('driver', 'guard ignores slope 4', F.guard, "if slope == 4 or", "if False or"),
        ('driver', 'guard answers 0 after the cancel', F.guard, "        cancel_general(S, effect_ret)\n        return 1", "        cancel_general(S, effect_ret)\n        return 0"),
        ('driver', 'general cancel: item 0x32 not cancelled', F.cancel_general, "if idx < 0x14 and it == 0x32:", "if idx < 0x14 and it == 0x3F:"),
        ('driver', 'general cancel: in-use not cleared', F.cancel_general, "    S.p(INUSE, 0)", "    pass"),
        # ---- the cancel
        ('cancel', 'type 24 -> 23', C, "S.g(e + 0x68) == 0x18", "S.g(e + 0x68) == 0x17"),
        ('cancel', 'status 2 -> 2 or 3', C, "S.g(e + 0x10) == 2:", "S.g(e + 0x10) in (2, 3):"),
        ('cancel', 'status 3 -> 4', C, "S.p(e + 0x10, 3)", "S.p(e + 0x10, 4)"),
        ('cancel', '+0x20 not cleared', C, "            S.p(e + 0x20, 0)\n", ""),
        ('cancel', '16 effects -> 15', C, "for _ in range(16):", "for _ in range(15):"),
        ('cancel', 'effect 18 -> 19', C, "('effect', 0, 0x12, 0,", "('effect', 0, 0x13, 0,"),
        ('cancel', 'effect variant 0 -> 2', C, "('effect', 0, 0x12, 0,", "('effect', 0, 0x12, 2,"),
        ('cancel', 'effect Z without the height draw', C, "(z + r2) & M", "z & M"),
        ('cancel', 'height draw bound 0x600001 -> 0x600000', C, "(a1 * 0x600001) >> 32", "(a1 * 0x600000) >> 32"),
        ('cancel', 'direction draw bound 0x20 -> 0x1F', C, "(a0 * 0x20) >> 32", "(a0 * 0x1F) >> 32"),
        ('cancel', 'direction taken from the 2nd step', C, "r1 = (a0 * 0x20) >> 32", "r1 = (a1 * 0x20) >> 32"),
        ('cancel', 'third draw bound 0x10001 -> 0x10000', C, "(a2 * 0x10001) >> 32", "(a2 * 0x10000) >> 32"),
        ('cancel', 'third draw also when no effect', C, "                if fx:\n                    a2 = lcg(S.g(RNG))", "                if True:\n                    a2 = lcg(S.g(RNG))"),
        ('cancel', 'force X table swapped with Y', C, "S.p(fx + 0x54, (D.s16(TABX + 2 * r1) << 9) & M)", "S.p(fx + 0x54, (D.s16(TABY + 2 * r1) << 9) & M)"),
        ('cancel', 'force X shift 9 -> 8', C, "(D.s16(TABX + 2 * r1) << 9)", "(D.s16(TABX + 2 * r1) << 8)"),
        ('cancel', 'force Y shift 9 -> 8', C, "(D.s16(TABY + 2 * r1) << 9)", "(D.s16(TABY + 2 * r1) << 8)"),
        ('cancel', 'force Z without the -0x8000', C, "(r3 - 0x8000) & M", "r3 & M"),
        ('cancel', 'force offsets +0x54/+0x58 swapped', C, "S.p(fx + 0x54, (D.s16(TABX", "S.p(fx + 0x58, (D.s16(TABX"),
        ('cancel', 'loop exclusive of the last slot', C, "if count < i:", "if count <= i:"),
        ('cancel', 'count of the entry not tested (<= 0)', C, "    if count <= 0:\n        return\n", ""),
        # ---- C65
        ('c65', 'window X 0x1400000 -> 0x13FFFFF', F.c65, "if WINDOW_X < abs32(dx):", "if 0x13FFFFF < abs32(dx):"),
        ('c65', 'window X strict -> inclusive', F.c65, "if WINDOW_X < abs32(dx):", "if WINDOW_X <= abs32(dx):"),
        ('c65', 'window Y 0xF00000 -> 0xEFFFFF', F.c65, "if WINDOW_Y < abs32(dy):", "if 0xEFFFFF < abs32(dy):"),
        ('c65', 'window Y strict -> inclusive', F.c65, "if WINDOW_Y < abs32(dy):", "if WINDOW_Y <= abs32(dy):"),
        ('c65', 'window X on dy and Y on dx', F.c65, "if WINDOW_X < abs32(dx):", "if WINDOW_X < abs32(dy):"),
        ('c65', 'first out of the window stops the search', F.c65, "        if WINDOW_X < abs32(dx):                         # slt v0, 0x1400000, v1 (signed)\n            continue", "        if WINDOW_X < abs32(dx):\n            return"),
        ('c65', 'out of the window in Y stops the search', F.c65, "        if WINDOW_Y < abs32(dy):\n            continue", "        if WINDOW_Y < abs32(dy):\n            return"),
        ('c65', 'every result in the window gets the push', F.c65, "        S.p(e + 0xD0, (s << 9) & M)\n        return", "        S.p(e + 0xD0, (s << 9) & M)"),
        ('c65', 'the last result in the window, not the first', F.c65, "    for k in range(n):\n        e = ptrs[k]\n        dx", "    for k in reversed(range(n)):\n        e = ptrs[k]\n        dx"),
        ('c65', 'index offset +0x14 -> +0x10', F.c65, "idx = (d + 0x14) & 0x1F", "idx = (d + 0x10) & 0x1F"),
        ('c65', 'index offset +0x14 -> +0x13', F.c65, "idx = (d + 0x14) & 0x1F", "idx = (d + 0x13) & 0x1F"),
        ('c65', 'index not masked', F.c65, "idx = (d + 0x14) & 0x1F", "idx = (d + 0x14) & 0x3F"),
        ('c65', 'table step 16 -> 8 bytes', F.c65, "COS256 + 16 * idx", "COS256 + 8 * idx"),
        ('c65', 'cos and sin tables swapped', F.c65, "c = D.s16(COS256 + 16 * idx)\n        s = D.s16(SIN256 + 16 * idx)", "c = D.s16(SIN256 + 16 * idx)\n        s = D.s16(COS256 + 16 * idx)"),
        ('c65', 'X factor 3 -> 2', F.c65, "((c * 3) << 8)", "((c * 2) << 8)"),
        ('c65', 'X shift 8 -> 9', F.c65, "((c * 3) << 8)", "((c * 3) << 9)"),
        ('c65', 'Y shift 9 -> 8', F.c65, "(s << 9) & M", "(s << 8) & M"),
        ('c65', 'push written on +0xCC/+0xD0 swapped', F.c65, "S.p(e + 0xCC, ((c * 3) << 8) & M)", "S.p(e + 0xD0, ((c * 3) << 8) & M)"),
        ('c65', 'push written on the tornado, not the target', F.c65, "S.p(e + 0xCC, ((c * 3) << 8) & M)", "S.p(a0 + 0xCC, ((c * 3) << 8) & M)"),
        ('c65', 'mask ClassA 1 -> 5', F.c65, "query(S, a0, 1, attr, mode)", "query(S, a0, 5, attr, mode)"),
        ('c65', 'mask ClassA 1 -> 8', F.c65, "query(S, a0, 1, attr, mode)", "query(S, a0, 8, attr, mode)"),
        ('c65', 'type & 0xF -> & 0x7', F.c65, "S.b(atk) & 0xF", "S.b(atk) & 0x7"),
        ('c65', 'type = low nibble of a fixed 11', F.c65, "attr = S.b(atk) & 0xF", "attr = 11"),
        ('c65', 'direction from the target to the tornado', F.c65, "        dx = (S.g(e + 0x114) - S.g(a0 + 0x114)) & M\n        dy = (S.g(e + 0x118) - S.g(a0 + 0x118)) & M\n        if WINDOW_X", "        dx = (S.g(a0 + 0x114) - S.g(e + 0x114)) & M\n        dy = (S.g(a0 + 0x118) - S.g(e + 0x118)) & M\n        if WINDOW_X"),
        ('c65', 'positions taken in whole pixels (>> 16)', F.c65, "        dx = (S.g(e + 0x114) - S.g(a0 + 0x114)) & M\n        dy = (S.g(e + 0x118) - S.g(a0 + 0x118)) & M\n        if WINDOW_X", "        dx = ((S.g(e + 0x114) - S.g(a0 + 0x114)) & M) >> 16 << 16\n        dy = (S.g(e + 0x118) - S.g(a0 + 0x118)) & M\n        if WINDOW_X"),
        ('c65', 'abs of the difference by Python abs on the unsigned word', F.abs32, "return s32(-x) if x < 0 else x", "return abs(x)"),
        ('c65', 'direction function: quadrant constant 0x18 -> 0x10', F.dirto, "v = v + 0x18", "v = v + 0x10"),
        ('c65', 'direction function: quadrant 8 - v -> 7 - v', F.dirto, "v = 8 - v", "v = 7 - v"),
        ('c65', 'direction function: threshold k=1 off by one', F.dirto, "if _THR[0] < a3:", "if _THR[0] + 1 < a3:"),
        ('c65', 'direction function: dy <= 0 -> dy < 0', F.dirto, "t0 = (2 if dy < 1 else 0)", "t0 = (2 if dy < 0 else 0)"),
        ('c65', 'direction function: max -> min', F.dirto, "a3 = a1 if a0 < a1 else a0", "a3 = a0 if a0 < a1 else a1"),
    ]
    killed_all = True
    survivors = []
    counts = {}
    for suite, label, fn, a, b in muts:
        vecs, impl = suites[suite]
        newfn, ns = patched(fn, a, b)
        old = getattr(F, fn.__name__)
        setattr(F, fn.__name__, newfn)
        try:
            killers = [v['id'] for v in vecs if not run_vector(suite, v, impl)]
        finally:
            setattr(F, fn.__name__, old)
        counts[(suite, label)] = len(killers)
        print('%-7s %-52s killed by %4d of %d vectors%s' % (suite, label, len(killers), len(vecs), '' if killers else '   *** SURVIVES'))
        if not killers:
            killed_all = False
            survivors.append((suite, label))
    # the corrected mode versus the binary on the C65 vectors, with the rule of e20-h4b1 (T0 (c)): a byte the vector does not list reads 0 (the binary never read the slot `count`; this rule is for this comparison ONLY)
    vecs = suites['c65'][0]

    class SViewZ(SView):
        def b(self, a):
            a &= M
            if a in self.o:
                return self.o[a]
            return self.mem.get(a, 0)

    def run_vector_z(vec, mode):
        v = SViewZ(vec)
        impl_c65(v, vec, mode=mode)
        return v.o == real_bytes(vec)
    diff = [v for v in vecs if not run_vector_z(v, 'corrected')]
    same = [v for v in vecs if run_vector_z(v, 'binary')]
    print('binary mode with the zero rule agrees on %d of %d C65 vectors' % (len(same), len(vecs)))
    print('corrected mode (inclusive bound + sort from 2) differs from the binary on %d of %d C65 vectors (kinds: %s; ids %s)' % (len(diff), len(vecs), sorted(set(v.get('kind') for v in diff)), [v['id'] for v in diff][:12]))
    print('%d mutants, %d killed, survivors: %s' % (len(muts), len(muts) - len(survivors), survivors))
    print('ALL MUTANTS KILLED' if killed_all else 'SOME MUTANT SURVIVES')


if __name__ == '__main__':
    main()
