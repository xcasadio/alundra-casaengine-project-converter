"""wind2_lib.py - h4e2 discovery (read-only): the per-tick key bench of the wind-2 cast (item 0x32, driver 0x80036218, C65 0x8007AF20, cancel 0x80034EC4) on a COPY of the e20-h4d2 harness (h4o/, itself the h4d1 critic's copy of
the e20-h4 oracle).  Written as a variation of fire1_lib.py (h4d2) and wind1_key.py (h4e1); the machine, the world and the real MIPS code are unchanged.

Nothing here knows an expected value; every number comes from the REAL code of ALUN_CD.EXE run by the machine.  What this adds to fire1_lib.run:
  * R-EL-1 (slot index written, template +0x48 = -1), R-EL-2 (_pf: the per-frame generator step), R-EL-4 bench (flat 52 x 60 field, hero (100,100) facing east, seed 0x12345678, Circle at tick 1);
  * the push: the events pass 0x800386D0 is followed by a read of +0xCC/+0xD0 of every entity (what C65 wrote this tick), the physics pass by a read of +0xDC/+0xE0 (adjusted), +0xE4/+0xE8 (final) and
    +0x13C (ForceAdjusted): the push is consumed and zeroed by the physics pass 0x80036828 / 0x800366FC, so it is never visible at the end of the tick;
  * watchers (no code replaced): the query return of C65 (0x8007AF64: the sorted candidates with their keys), the direction (0x8007AFE0), the choice (0x8007B02C: which target got the push);
  * the effect stub 0x8003BDD8 rotates its dummy slot over a pool and the three force words the cancel writes (+0x54, +0x58, +0x5C) are read back per effect (the stub of the harness zeroes ONE slot: the forces were lost);
  * variants (labelled in the key's meta, never for the faithful keys): query 'dec' (binary query + a decoy non-ClassA block born last: the exclusive bound is moot), 'fix' (inclusive bound by raising the count word
    during the call + the sort from 2 results, the production defaults of Q-H4B-2 and Q-H4B-3), 'bin' (the binary query), 'qfix' (the same by patching three instructions as h4d2 did);
    target_flags: the bits ORed on the targets (ClassA = 1 by default; 0 = a block that is not class A); target_set: bits set and cleared on the flags of every target (enemy-like variants).
"""
import os
import sys
import json

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import spellworld as S
import world as W
import trace_targets as T
import machine as MM
from machine import s32, M32

HERO = 0x80127D30
STRIDE = 0x294
RNG = 0x80098708
COUNT = 0x80134360
MULT, ADD = 0x7D2B89DD, 0xE06A02E7
PTR = 0x80127130            # wind 2 keeps the tornado pointer in 0x80127130 and its identity in 0x80127134 (fire 1: 0x8012711C / 0x80127120)
IDENT = 0x80127134
INUSE, PHASE, COUNTER = 0x80127164, 0x80127160, 0x8012715C
PTRS, KEYS = 0x800CC058, 0x800CC158
TILES = W.TILES
ROW = W.ROW
POOL = 0x801F0000
POOL_N = 40
EVENTS_PASS, PHYS_PASS = 0x800386D0, 0x80038364


def ent(i):
    return HERO + STRIDE * i


def slot_of(p):
    p &= M32
    d = p - HERO
    if 0 <= d < 64 * STRIDE and d % STRIDE == 0:
        return d // STRIDE
    return None


def lcg(s):
    return (s * MULT + ADD) & M32


def draws(s0, s1, limit=64):
    s = s0
    for k in range(limit + 1):
        if s == s1:
            return k
        s = lcg(s)
    return None


def set_cells(m, cells):
    for row in range(60):
        for col in range(52):
            a = TILES + 0x604 + row * ROW + col * 8
            hb, sl, wk, gp = cells(col, row)
            m.poke16(a, wk | (gp << 8))
            m.poke8(a + 2, sl)
            m.poke8(a + 3, hb)


def cells_cols(c0, c1, val, r0=0, r1=59):
    def f(col, row):
        return val if (c0 <= col <= c1 and r0 <= row <= r1) else (0, 0, 0, 0)
    return f


def cells_union(*fs):
    def f(col, row):
        for g in fs:
            v = g(col, row)
            if v != (0, 0, 0, 0):
                return v
        return (0, 0, 0, 0)
    return f


FIELDS = [('status', 0x10), ('hp', 0x14), ('id', 0x04), ('type', 0x68), ('flags', 0x6C), ('anim_t', 0x88), ('dir_t', 0x8C), ('anim_c', 0x90), ('dir_c', 0x94), ('row', 0x98),
          ('animend', 0xAC), ('b4', 0xB4), ('fz', 0xB8), ('fx', 0xC4), ('fy', 0xC8), ('adjx', 0xDC), ('adjy', 0xE0), ('finx', 0xE4), ('finy', 0xE8), ('finz', 0xEC),
          ('x', 0x114), ('y', 0x118), ('z', 0x11C), ('adj13c', 0x13C), ('ground', 0x144), ('slope', 0x18C),
          ('cnt1c', 0x1C), ('c20', 0x20), ('c28', 0x28), ('c1cc', 0x1CC), ('c1d0', 0x1D0), ('hitc', 0x220), ('b274', 0x274), ('b278', 0x278), ('b27c', 0x27C), ('atk', 0x1C8), ('bal', 0x1C4)]


def snap_entity(m, i):
    e = ent(i)
    d = {}
    for name, off in FIELDS:
        d[name] = m.peeks(e + off)
    d['flags'] = m.peek(e + 0x6C)
    d['touch'] = slot_of(m.peek(e + 0x224)) if m.peek(e + 0x224) else None
    d['box'] = [m.peeks(e + 0x1D4 + 4 * k) for k in range(6)]
    d['hb'] = [m.peeks(e + 0x1FC + 4 * k) for k in range(3)] + [m.peeks(e + 0x214 + 4 * k) for k in range(3)]
    p = m.peek(e + 0x1C8)
    d['atk_attr'] = (m.peek(p) & 0xFF) if p else None
    d['atk_pow'] = ((m.peek(p) >> 8) & 0xFF) if p else None
    return d


def snap_all(m):
    out = {}
    for i in range(0, 64):
        if m.peeks(ent(i) + 0x10):
            out[i] = snap_entity(m, i)
    return out


# ---- watchers: a class-level wrapper of Machine.exec1 (the interpreter itself is untouched) ---------------------------------------------------------------------------------------------
_orig_exec1 = MM.Machine.exec1


def _exec1(self, pc, w):
    wt = getattr(self, 'watch', None)
    if wt:
        cb = wt.get(pc)
        if cb is not None:
            cb(self)
    return _orig_exec1(self, pc, w)


MM.Machine.exec1 = _exec1


def patch_query_sort2(m):
    """0x8003B0B4 `slti v0,s0,3` -> `slti v0,s0,2` : the sort runs from two results (Q-H4B-3, corrected)"""
    assert m.peek(0x8003B0B4) == 0x2A020003
    m.poke(0x8003B0B4, 0x2A020002)


def patch_query_corrected(m):
    """INFERENCE variant exactly as h4d2 (fire1_make_keys.patch_query_corrected): inclusive bound + sort from 2, three instructions patched"""
    assert m.peek(0x8003AF98) == 0x0163102A and m.peek(0x8003AFA8) == 0x00607021 and m.peek(0x8003B0B4) == 0x2A020003
    m.poke(0x8003AF98, 0x0003102A)
    m.poke(0x8003AFA8, 0x246E0001)
    m.poke(0x8003B0B4, 0x2A020002)


def run(ticks=260, seed=0x12345678, pf=True, hurt=None, targets=(), cells=None, hero=(100, 100), hero_dir=24, remove=None, hp=5000, item=0x32, mp=4,
        query='bin', decoy=None, target_flags=1, target_set=None, target_clear=None, target_z=None, extra_blocks=(), hook=None, hook_after=None, full_slots=None, spawn154=None,
        indices=(1, 2, 16, 17, 19, 20, 21, 22, 23, 24, 25), pad_hold=None):
    """targets: list of (x_px, y_px) or dicts {x, y, z, flags_or, set, clear, hp}; query: 'bin' | 'dec' | 'fix' | 'qfix' ; decoy: (x, y) of a non-ClassA block born after the targets"""
    m, STATS, placed = S.make(item=item, mp=mp, mpmax=4, seed=seed, indices=indices)
    m.poke(0x80134368 + 0x48, 0xFFFFFFFF)                      # R-EL-1
    for i in range(1, 64):
        m.poke(ent(i), i)
        m.poke(ent(i) + 0x48, 0xFFFFFFFF)
    if cells is not None:
        set_cells(m, cells)
    P = ent(0)
    if hero != (100, 100):
        m.poke(P + 0x114, hero[0] << 16)
        m.poke(P + 0x118, hero[1] << 16)
    if hero_dir != 24:
        m.poke(P + 0x8C, hero_dir)
    tptrs = []
    for k, tg in enumerate(targets):
        if isinstance(tg, dict):
            x, y = tg['x'], tg['y']
            z = tg.get('z', 0)
            tf, ts, tc, thp = tg.get('flags_or', target_flags), tg.get('set', target_set), tg.get('clear', target_clear), tg.get('hp', hp)
        else:
            x, y = tg
            z, tf, ts, tc, thp = 0, target_flags, target_set, target_clear, hp
        p = T.spawn_global(m, 25, x, y, z)
        assert p, 'target spawn failed'
        fl = m.peek(p + 0x6C) | tf
        if ts:
            fl |= ts
        if tc:
            fl &= ~tc
        m.poke(p + 0x6C, fl & M32)
        m.poke(p + 0x14, thp)
        tptrs.append(p)
    decoy_ptr = None
    if decoy:
        decoy_ptr = T.spawn_global(m, 25, decoy[0], decoy[1], 0)
        assert decoy_ptr, 'decoy spawn failed'
    for (x, y) in extra_blocks:                                  # blocks that are not class A, born last (fill the table, or stand in the way)
        p = T.spawn_global(m, 25, x, y, 0)
        assert p, 'extra block spawn failed'
    if query == 'qfix':
        patch_query_corrected(m)
    elif query == 'fix':
        patch_query_sort2(m)
    st = dict(raised=False, t=0, in_tick=False)
    cur = dict(queries=[], dirs=[], fx=[])

    def w_qcall(mm):                                              # first instruction of the query: 'fix' raises the count word by one for the call (inclusive bound)
        if query == 'fix':
            mm.poke(COUNT, mm.peek(COUNT) + 1)
            st['raised'] = True

    def w_qret(mm):                                               # 0x8007AF64: just after the jal of C65 returns
        n = mm.r[2] & M32
        if query == 'fix' and st['raised']:
            mm.poke(COUNT, mm.peek(COUNT) - 1)
            st['raised'] = False
        cands = [(slot_of(mm.peek(PTRS + 4 * k)), mm.peek(KEYS + 4 * k)) for k in range(n)]
        cur['queries'].append(dict(count_word=mm.peeks(COUNT), n=n, cands=cands, caller=slot_of(mm.r[17]), attack_type=None))

    def w_dir(mm):                                                # 0x8007AFE0: the direction function returned (v0), s0 = the target
        cur['dirs'].append(dict(target=slot_of(mm.r[16]), d=mm.r[2] & M32))

    m.watch = {0x8003AF70: w_qcall, 0x8007AF64: w_qret, 0x8007AFE0: w_dir}
    # the effect stub: a pool of dummy slots, the forces the cancel writes are read back after the tick
    pool_state = dict(k=0, log=[])

    def fx_stub(mm):
        sp = mm.r[29]
        args = [mm.r[4], mm.r[5], mm.r[6], mm.r[7]] + [mm.peek(sp + 0x10 + 4 * i) for i in range(6)]
        mm.journal.append((mm.tick_no, 'effect_3BDD8', [x & M32 for x in args]))
        slot = POOL + 0x300 * (pool_state['k'] % POOL_N)
        pool_state['k'] += 1
        mm.zero(slot, 0x300)
        mm.r[2] = slot
        pool_state['log'].append((mm.tick_no, slot))
    m.hooks[0x8003BDD8] = fx_stub
    m.uninit_reads.clear()
    m.journal.clear()
    pad = W.Pad()
    rows = []
    jn = 0
    prev_1d0 = {p: 0 for p in tptrs}
    for t in range(1, ticks + 1):
        if hurt is not None and t == hurt:
            m.poke(P + 0x88, 0x31)
        if remove and t in remove:
            for k in remove[t]:
                m.poke(tptrs[k] + 0x10, 4)
        resolved = []
        for k, p in enumerate(tptrs):
            tc = m.peek(p + 0x224)
            if tc and m.peeks(p + 0x10) in (2, 3):
                typ = m.peeks(tc + 0x68)
                before = m.peeks(p + 0x14)
                m.call(0x8003A374, p)
                after = m.peeks(p + 0x14)
                resolved.append((k, typ, before - after))
        if hook:
            hook(m, t)
        rng0 = m.peek(RNG)
        m.tick_no = t
        cur['queries'], cur['dirs'] = [], []
        pool_state['log'] = []
        # one logic tick: the pad words, then the passes of 0x8003B388 in the binary's order, with a read after the events pass and after the physics pass
        hold = (W.CIRCLE if t == 1 else 0)
        if pad_hold and pad_hold[0] <= t <= pad_hold[1]:
            hold |= pad_hold[2]
        pad.update(hold)
        W.write_pad(m, pad)
        push = {}
        for a in W.PASSES:
            W.run_pass(m, a)
            if a == EVENTS_PASS:
                for i in range(0, 64):
                    if m.peeks(ent(i) + 0x10):
                        cc, d0 = m.peeks(ent(i) + 0xCC), m.peeks(ent(i) + 0xD0)
                        if cc or d0:
                            push[i] = [cc, d0]
        rng1 = m.peek(RNG)
        rng2 = rng1
        if pf:
            rng2 = lcg(rng1)
            m.poke(RNG, rng2)
        hits = []
        for k, p in enumerate(tptrs):
            c = m.peeks(p + 0x1D0)
            if c == 0x19 and prev_1d0[p] != 0x19:
                hits.append(k)
            prev_1d0[p] = c
        ev = [(j[1], list(j[2]) if isinstance(j[2], (list, tuple)) else j[2]) for j in m.journal[jn:] if j[0] == t and not j[1].startswith('pass_')]
        jn = len(m.journal)
        fxforce = [[m.peeks(slot + 0x54), m.peeks(slot + 0x58), m.peeks(slot + 0x5C)] for (tk, slot) in pool_state['log']]
        ents = snap_all(m)
        rows.append(dict(t=t, hero_anim_t=m.peeks(P + 0x88), hero_anim_c=m.peeks(P + 0x90), inuse=m.peeks(INUSE), phase=m.peeks(PHASE), counter=m.peeks(COUNTER),
                         mp=m.peek(STATS + 4) & 0xFFFF, ptr=m.peek(PTR), ptr_slot=slot_of(m.peek(PTR)) if m.peek(PTR) else None,
                         ident=m.peeks(IDENT), count=m.peeks(COUNT), rng0=rng0, rng1=rng1, rng2=rng2, draws=draws(rng0, rng1), ents=ents,
                         hits=hits, resolved=resolved, hp=[m.peeks(p + 0x14) for p in tptrs], journal=ev, push=push, queries=list(cur['queries']), dirs=list(cur['dirs']), fxforce=fxforce))
        if hook_after:
            hook_after(m, t)
    return dict(rows=rows, targets=[slot_of(p) for p in tptrs], decoy=slot_of(decoy_ptr) if decoy_ptr else None,
                uninit=sorted((pc, a, n, c) for (pc, a, n), c in m.uninit_reads.items()), m=m)


def jfmt(name, a):
    if name == 'sound':
        return 'snd(%d)' % a
    if name.startswith('effect'):
        x = [v if v < 0x80000000 else v - (1 << 32) for v in a]
        kind = 'fx' if name == 'effect_3BDD8' else 'attach'
        if kind == 'fx':
            return 'fx(id=%d,a2=%d,x=%d,y=%d,z=%d)' % (x[1], x[2], x[3], x[4], x[5])
        return 'attach(id=%d,a2=%d,a3=%#x,a4=%d)' % (x[1], x[2], a[3], x[4])
    return '%s%s' % (name, a)
