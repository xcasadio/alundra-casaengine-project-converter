"""myvec.py - critic of h4e2: MY OWN models (written from my own capstone listings) of the wind-2 pilot 0x80036218, the cancel 0x80034EC4
and the handler C65 0x8007AF20, checked against the REAL code of ALUN_CD.EXE run on the MIPS interpreter of the h4b machine (vech/), on states drawn by me.
usage: python -B myvec.py N_DRIVER N_C65 SEED [mutants]
"""
import sys, struct, random, json, os, collections
HERE = os.path.dirname(os.path.abspath(__file__))
BASE = os.path.join(HERE, '..', 'base')
sys.path.insert(0, os.path.join(BASE, 'vech'))
sys.path.insert(0, HERE)
import machine as MC
import mdis as MD

M32 = 0xFFFFFFFF
HERO = 0x80127D30
STRIDE = 0x294
A_LCG, C_LCG = 0x7D2B89DD, 0xE06A02E7


def ent(i): return HERO + STRIDE * i
def s32(x):
    x &= M32
    return x - (1 << 32) if x & 0x80000000 else x
def u32at(a): return struct.unpack_from('<I', MD.D, MD.off(a))[0]
def s16at(a): return struct.unpack_from('<h', MD.D, MD.off(a))[0]


SIN = [s16at(0x800204F0 + 2 * i) for i in range(256)]
COS = [s16at(0x800206F0 + 2 * i) for i in range(256)]
TABX = [s16at(0x80023654 + 2 * i) for i in range(32)]
TABY = [s16at(0x80023694 + 2 * i) for i in range(32)]
THR = []
_a = 0x80022688
while True:
    v = u32at(_a); THR.append(v)
    if v == 0xFFFFFFFF: break
    _a += 4
DTAB = lambda i: s16at(0x80022488 + 2 * i)


def direction(dx, dy):
    """0x8002E814 ported from my own listing"""
    dx &= M32; dy &= M32
    t0 = 2 * (1 if s32(dy) < 1 else 0) + (1 if s32(dx) < 0 else 0)
    a0 = (-dx) & M32 if s32(dx) < 0 else dx
    a1 = (-dy) & M32 if s32(dy) < 0 else dy
    a3 = a1 if a0 < a1 else a0
    k = 0
    while THR[k] < a3: k += 1
    a0 >>= (k & 31); a1 >>= (k & 31)
    v1 = DTAB((a1 << 4) + a0)
    if t0 == 1: v1 = 8 - v1
    elif t0 == 0: v1 = v1 + 0x18
    elif t0 == 2: v1 = 0x18 - v1
    else: v1 = v1 + 8
    return v1 & 0x1F


class Pre:
    """read view over a snapshot of RAM"""
    def __init__(self, ram): self.r = ram
    def w(self, a): return struct.unpack_from('<I', self.r, a & 0x1FFFFFFF)[0]
    def b(self, a): return self.r[a & 0x1FFFFFFF]
    def h(self, a): return struct.unpack_from('<H', self.r, a & 0x1FFFFFFF)[0]


class Out:
    """model writes (bytewise) + journals"""
    def __init__(self): self.wr = {}; self.spawns = []; self.effects = []
    def sw(self, a, v):
        for i in range(4): self.wr[(a + i) & M32] = (v >> (8 * i)) & 0xFF


# ---------------------------------------------------------------- the cancel 0x80034EC4 (model, MY listing)
def cancel_model(P, O, eff_rets, mut=None):
    mut = mut or {}
    count = s32(P.w(0x80134360))
    rng = P.w(0x80098708)
    k_eff = 0
    top = count + (1 if mut.get('incl') else 0)
    s6 = 1
    if count <= 0: return
    while True:
        e = ent(s6)
        if P.w(e + 0x68) == mut.get('type', 0x18) and P.w(e + 0x10) == mut.get('stat_req', 2):
            O.sw(e + 0x10, mut.get('stat_new', 3))
            if not mut.get('keep_block'): O.sw(e + 0x20, 0)
            for i in range(mut.get('n', 16)):
                s1 = (rng * A_LCG + C_LCG) & M32
                s2 = (s1 * A_LCG + C_LCG) & M32
                rng = s2
                r1 = (s1 * mut.get('m1', 0x20)) >> 32
                r2 = (s2 * mut.get('mulz', 0x600001)) >> 32
                x, y, z = P.w(e + 0x114), P.w(e + 0x118), P.w(e + 0x11C)
                eid = mut.get('eid', 0x12)
                if mut.get('swapxy_fx'): x, y = y, x
                zz = (z + r2) & M32
                if mut.get('no_z_base'): zz = r2 & M32
                O.effects.append((0, eid, mut.get('var', 0), x, y, zz))
                ptr = eff_rets[k_eff] if k_eff < len(eff_rets) else 0
                k_eff += 1
                if ptr != 0 or mut.get('nocond'):
                    s3 = (rng * A_LCG + C_LCG) & M32
                    rng = s3
                    r3 = (s3 * 0x10001) >> 32
                    if ptr:
                        tx_, ty_ = (TABY, TABX) if mut.get('swap_tabs') else (TABX, TABY)
                        O.sw(ptr + 0x54, (tx_[r1] << mut.get('fsh', 9)) & M32)
                        O.sw(ptr + 0x58, (ty_[r1] << mut.get('fsh', 9)) & M32)
                        O.sw(ptr + 0x5C, (r3 - mut.get('zoff', 0x8000)) & M32)
        s6 += 1
        if mut.get('count_excl'):
            if s6 >= count: break
        elif count < s6: break
    O.sw(0x80098708, rng)
    if mut.get('kill_rng'): O.wr.pop(0x80098708, None)


def dispatcher_model(P, O, eff_rets, mut=None):
    """0x800350C0 for the item in [0x80127164]: only item 0x32 matters here (-> cancel then item = 0); 0: nothing; other: not exercised"""
    item = P.w(0x80127164)
    if item == 0: return
    assert item == 0x32
    cancel_model(P, O, eff_rets, mut)
    O.sw(0x80127164, 0)


def guard_model(P, O, eff_rets, mut=None):
    mut = mut or {}
    slope = P.w(HERO + 0x18C); anim = P.w(HERO + 0x88)
    if slope == 4 and not mut.get('noslope'):
        dispatcher_model(P, O, eff_rets, mut); return 1
    if mut.get('guard_ge3'):
        if ((anim - 0x32) & M32) < 3: return 0
    elif ((anim - 0x32) & M32) < 2: return 0
    dispatcher_model(P, O, eff_rets, mut); return 0 if mut.get('guard_ret0') else 1


def driver_model(P, O, spawn_ret, eff_rets, mut=None):
    mut = mut or {}
    phase = s32(P.w(0x80127160))
    if phase == 1:
        g = 0 if mut.get('phase1_no_guard') else guard_model(P, O, eff_rets, mut)
        if g: return 1
        ptr = P.w(0x80127130)
        ident = P.w(0x80127134)
        if P.w(ptr + 4) == ident and not mut.get('ident_ignored'): return 0
        if mut.get('ident_inv') and P.w(ptr + 4) != ident: return 0
        O.sw(HERO + 0x88, mut.get('end_anim', 0x34))
        O.sw(0x80127160, 2)
        return 0
    if phase == 0:
        g = guard_model(P, O, eff_rets, mut)
        if g: return 1
        if P.w(HERO + 0x88) != mut.get('hold_anim', 0x33): return 0
        O.spawns.append((HERO, 0, mut.get('sprite', 24), P.w(HERO + 0x114), P.w(HERO + 0x118), (P.w(HERO + 0x11C) + mut.get('dz', 0)) & M32, 0))
        if not (mut.get('ptr_after_null') and spawn_ret == 0): O.sw(0x80127130, spawn_ret)
        if spawn_ret == 0: return 0 if mut.get('null_ret0') else 1
        if not mut.get('ident_not_stored'): O.sw(0x80127134, P.w(spawn_ret + 4))
        O.sw(0x80127160, 1)
        return 0
    if phase == 2:
        if mut.get('phase2_guard'):
            if guard_model(P, O, eff_rets, mut): return 1
        if mut.get('phase2_inv'): return 1 if P.w(HERO + 0x88) == 0x34 else 0
        return 0 if P.w(HERO + 0x88) == 0x34 else 1
    return 0


# ---------------------------------------------------------------- the query 0x8003AF70 + sort, from the DLL's TargetQuery (C#) and the binary's flags
def key_of(P, e, caller):
    dx = s32(P.w(e + 0x114) - P.w(caller + 0x114)) >> 16
    dy = s32(P.w(e + 0x118) - P.w(caller + 0x118)) >> 16
    return (dx * dx + dy * dy) & M32


def sort(res, keys, lo, hi, thr_mut=None):
    i, j = lo, hi
    pivot = ((keys[lo] + keys[hi]) & M32) >> 1
    while True:
        while keys[i] < pivot: i += 1
        while pivot < keys[j]: j -= 1
        if i < j:
            keys[i], keys[j] = keys[j], keys[i]
            res[i], res[j] = res[j], res[i]
            i += 1; j -= 1
            continue
        break
    if lo < i - 1: sort(res, keys, lo, i - 1)
    if j + 1 < hi: sort(res, keys, j + 1, hi)


def query_model(P, caller, mask, typ, count, mut=None):
    mut = mut or {}
    last = count if mut.get('incl') else count - 1
    found = []; keys = []
    for slot in range(1, last + 1):
        e = ent(slot)
        if e == caller: continue
        st = P.w(e + 0x10)
        if st not in ((2,) if mut.get('only2') else (2, 3)): continue
        if P.w(e + 0x20) != 0 and not mut.get('no_block'): continue
        if (P.w(e + 0x6C) & mask) == 0: continue
        if (P.w(e + 0x1D0) != 0 and not mut.get('no_1d0')) or (P.w(e + 0x1CC) != 0 and not mut.get('no_1cc')): continue
        if (P.w(e + 0xB4) & 0x40) and not mut.get('no_b4'): continue
        sheet = P.w(e + 0x1C4)
        if sheet == 0: continue
        if (P.b(sheet + 2 + typ) & 0xC0) == 0x80: continue
        found.append(e); keys.append(key_of(P, e, caller))
    thr = mut.get('sort_thr', 3)
    if len(found) >= thr and len(found) > 0:
        sort(found, keys, 0, len(found) - 1)
    return found


def c65_model(P, O, self_ptr, mut=None):
    mut = mut or {}
    count = s32(P.w(0x80134360))
    typ = P.b(P.w(self_ptr + 0x1C8)) & (0x7 if mut.get('type7') else 0xF)
    found = query_model(P, self_ptr, mut.get('mask', 1), typ, count, mut)
    wx, wy = mut.get('wx', 0x1400000), mut.get('wy', 0xF00000)
    for e in found:
        dx = s32(P.w(e + 0x114) - P.w(self_ptr + 0x114))
        dy = s32(P.w(e + 0x118) - P.w(self_ptr + 0x118))
        if mut.get('swapxy'): dx, dy = dy, dx
        ax = -dx if dx < 0 else dx
        ay = -dy if dy < 0 else dy
        if mut.get('abs_python'):
            pass
        else:
            ax = s32(ax); ay = s32(ay)          # negu on 0x80000000 stays negative
        if mut.get('nonstrict'):
            out_x = wx <= ax; out_y = wy <= ay
        else:
            out_x = wx < ax; out_y = wy < ay
        if out_x or out_y:
            if mut.get('stop_at_first_out'): return
            continue
        d = direction(dx, dy)
        idx = (d + mut.get('off', 0x14)) & 0x1F
        if mut.get('inv_dir'): idx = (-idx) & 0x1F
        cosv = COS[8 * idx]; sinv = SIN[8 * idx]
        if mut.get('swap_cs'): cosv, sinv = sinv, cosv
        oldx, oldy = (P.w(e + 0xCC), P.w(e + 0xD0)) if mut.get('accum') else (0, 0)
        if mut.get('clear_others'):
            for o in found:
                if o != e: O.sw(o + 0xCC, 0); O.sw(o + 0xD0, 0)
        O.sw(e + 0xCC, (oldx + ((cosv * mut.get('fx', 3)) << mut.get('sx', 8))) & M32)
        O.sw(e + 0xD0, (oldy + (sinv << mut.get('sy', 9))) & M32)
        if not mut.get('push_all'): return


# ---------------------------------------------------------------- the machine
class Bench:
    def __init__(self):
        self.m = MC.Machine()
        self.m.watch_uninit = True
        self.writes = []
        m = self.m
        ow, oh, ob = m.ww, m.wh, m.wb
        def ww(a, v): self.writes.append((a & M32, 4, v & M32)); ow(a, v)
        def wh(a, v): self.writes.append((a & M32, 2, v & 0xFFFF)); oh(a, v)
        def wb(a, v): self.writes.append((a & M32, 1, v & 0xFF)); ob(a, v)
        m.ww, m.wh, m.wb = ww, wh, wb
        self.spawn_ret = 0
        self.eff_rets = []
        self.spawns = []; self.effects = []
        def spawn(mm):
            sp = mm.r[29]
            self.spawns.append(tuple(x & M32 for x in [mm.r[4], mm.r[5], mm.r[6], mm.r[7], mm.peek(sp + 0x10), mm.peek(sp + 0x14), mm.peek(sp + 0x18)]))
            mm.r[2] = self.spawn_ret
        def effect(mm):
            sp = mm.r[29]
            k = len(self.effects)
            self.effects.append(tuple(x & M32 for x in [mm.r[4], mm.r[5], mm.r[6], mm.r[7], mm.peek(sp + 0x10), mm.peek(sp + 0x14)]))
            mm.r[2] = self.eff_rets[k] if k < len(self.eff_rets) else 0
        m.hooks[0x80039F58] = spawn
        m.hooks[0x8003BDD8] = effect
        self.base_ram = None

    def reset_world(self):
        m = self.m
        # blank the whole RAM region of the entities, the arrays and the scratch areas (everything above the image is mine)
        for a in range(0x80127000, 0x80128000 + 0x294 * 64 // 1, 0x1000):
            pass


def blank(m):
    """zero every byte the vectors use outside the EXE image; mark them initialised so the interpreter never flags them (every read is of a byte I chose)"""
    for lo, hi in ((0x80127000, 0x8012C000), (0x80134300, 0x80134400), (0x800CC000, 0x800CC300), (0x801E0000, 0x801F0000), (0x80098700, 0x80098710), (0x80127100, 0x80127200)):
        # keep the image bytes (the EXE image spans 0x80020000..0x800CA800): addresses below 0x800CA800 are code/data; the words I use there are RNG at 0x80098708 (data) -> written explicitly
        pass


def run_vector_driver(B, rnd, kind=None):
    m = B.m
    N = rnd.randint(0, 8)
    # entities
    def poke(a, v): m.poke(a, v)
    # clear the entity table region and the globals used
    m.zero(HERO, STRIDE * 12)
    for g in (0x80127160, 0x80127130, 0x80127134, 0x80127164, 0x8012715C): m.poke(g, 0)
    hero_x, hero_y, hero_z = rnd.getrandbits(32), rnd.getrandbits(32), rnd.getrandbits(32)
    anim = rnd.choice([0x31, 0x32, 0x33, 0x33, 0x34, 0x34, 0x35, 0, 0x30, rnd.getrandbits(8)])
    slope = rnd.choice([0, 1, 2, 3, 4, 4, 5, 8, rnd.getrandbits(4)])
    poke(HERO + 0x88, anim); poke(HERO + 0x18C, slope)
    poke(HERO + 0x114, hero_x); poke(HERO + 0x118, hero_y); poke(HERO + 0x11C, hero_z)
    poke(HERO + 0x10, 2); poke(HERO + 0x04, 1)
    stat_pool = [2, 2, 2, 3, 0, 1, 4, 5]
    count = 0
    n_tor = 0
    for i in range(1, N + 1):
        e = ent(i)
        typ = rnd.choice([0x18, 0x18, 0x18, 0x19, 0x17, 0x118, rnd.getrandbits(9)])
        st = rnd.choice(stat_pool)
        poke(e + 0x68, typ); poke(e + 0x10, st); poke(e + 0x20, rnd.choice([0, 0, 0, 0x80127D30]))
        poke(e + 0x114, rnd.getrandbits(32)); poke(e + 0x118, rnd.getrandbits(32)); poke(e + 0x11C, rnd.getrandbits(32))
        poke(e + 0x04, rnd.randint(1, 0xFFFF))
        if st not in (0, 4): count = i
    if rnd.random() < 0.15: count = rnd.randint(0, 9)
    poke(0x80134360, count)
    poke(0x80098708, rnd.getrandbits(32))
    phase = rnd.choice([0, 0, 1, 1, 2, 2, -1, 3, rnd.getrandbits(32)])
    poke(0x80127160, phase)
    item = 0x32 if rnd.random() < 0.9 else 0
    poke(0x80127164, item)
    # pointer / identity
    slot = rnd.randint(0, 11)
    ptr = ent(slot)
    poke(0x80127130, ptr)
    ident_stored = m.peek(ptr + 4)
    poke(0x80127134, ident_stored if rnd.random() < 0.5 else rnd.getrandbits(32))
    # stubs
    B.spawn_ret = ent(rnd.randint(1, 11)) if rnd.random() < 0.8 else 0
    nfx = 16 * 12
    pool = [0x801E8000 + 0x100 * k for k in range(nfx)]
    for p in pool: m.zero(p, 0x100)
    B.eff_rets = [pool[k] if rnd.random() > 0.25 else 0 for k in range(nfx)]
    B.writes.clear(); B.spawns.clear(); B.effects.clear()
    pre = bytearray(m.ram)
    ret = m.call(0x80036218, 0)
    post = bytearray(m.ram)
    # model
    P = Pre(pre); O = Out()
    mret = driver_model(P, O, B.spawn_ret, B.eff_rets)
    exp = bytearray(pre)
    for a, v in O.wr.items(): exp[a & 0x1FFFFFFF] = v
    # normalise the stack
    for buf in (post, exp):
        buf[0x1FF000:0x1FFF00] = bytes(0xF00)
    ok = (bytes(post) == bytes(exp)) and ((ret & M32) == mret) and (B.spawns == O.spawns) and (B.effects == O.effects)
    info = dict(phase=phase, anim=anim, slope=slope, item=item, ret=ret & M32, mret=mret, n_eff=len(B.effects), n_sp=len(B.spawns))
    if not ok:
        diffs = [a for a in range(0x100000 // 1) if False]
        # locate first differences
        bad = []
        for i in range(0, 0x200000):
            if post[i] != exp[i]:
                bad.append(0x80000000 + i)
                if len(bad) > 6: break
        info['bad'] = [hex(x) for x in bad]
        info['sp_ok'] = B.spawns == O.spawns; info['fx_ok'] = B.effects == O.effects
    return ok, info, pre, (B.spawn_ret, list(B.eff_rets), phase, ret & M32, list(B.spawns), list(B.effects), bytes(post))


TYPE_ATK = 0x801E7000
SHEET0 = 0x801E0000


def build_c65_world(m, rnd, B):
    m.zero(HERO, STRIDE * 12)
    for a in range(SHEET0, SHEET0 + 0x40 * 16): m.wb(a, 0)
    m.zero(0x800CC058, 0x200)
    m.zero(TYPE_ATK, 0x40)
    nsl = rnd.randint(2, 9)                         # slots 1..nsl
    self_slot = rnd.randint(1, nsl)
    sp = ent(self_slot)
    atk_byte = rnd.choice([11, 11, 11, 11, 11, rnd.getrandbits(8)])
    m.poke8(TYPE_ATK, atk_byte)
    typ = atk_byte & 0xF
    sx, sy = rnd.getrandbits(32), rnd.getrandbits(32)
    if rnd.random() < 0.6:
        sx = rnd.randint(0, 0x7FFFFFF); sy = rnd.randint(0, 0x7FFFFFF)
    count = 0
    # the self entity (tornado)
    for i in range(1, nsl + 1):
        e = ent(i)
        if i == self_slot:
            m.poke(e + 0x10, 2); m.poke(e + 0x6C, 0x6144); m.poke(e + 0x68, 24)
            m.poke(e + 0x114, sx); m.poke(e + 0x118, sy); m.poke(e + 0x1C8, TYPE_ATK)
            m.poke(e + 0x1C4, SHEET0 + 0x40 * i)
            count = i
            continue
        st = rnd.choice([2, 2, 2, 2, 3, 0, 4, 1])
        m.poke(e + 0x10, st)
        if st not in (0, 4): count = i
        m.poke(e + 0x6C, rnd.choice([1, 1, 1, 0x2001, 0x6144, 0, 0x100, 5, rnd.getrandbits(32)]))
        m.poke(e + 0x20, rnd.choice([0, 0, 0, 0, 0, ent(1)]))
        m.poke(e + 0x1D0, rnd.choice([0, 0, 0, 0, 25, 3]))
        m.poke(e + 0x1CC, rnd.choice([0, 0, 0, 0, 0, 7]))
        m.poke(e + 0xB4, rnd.choice([0, 0, 0, 0, 0x40, 0x50, 0x10]))
        # sheet
        sh = SHEET0 + 0x40 * i
        m.poke(e + 0x1C4, sh)
        for k in range(0, 20):
            r = rnd.choice([0x10, 0x10, 0x40, 0x80, 0x80, 0xC0, 0x00, rnd.getrandbits(8)]) if True else 0
            m.poke8(sh + 2 + k, r)
        mode = rnd.random()
        if mode < 0.35:
            # near the window edges
            px = rnd.choice([0x1400000, 0x1400001, 0x13FFFFF, -0x1400000, -0x1400001, -0x13FFFFF, 0, 0x3C0000])
            py = rnd.choice([0xF00000, 0xF00001, 0xEFFFFF, -0xF00000, -0xF00001, -0xEFFFFF, 0, 0x100000])
            tx, ty = (sx + px) & M32, (sy + py) & M32
            if rnd.random() < 0.5: tx = (sx + px) & M32; ty = (sy + rnd.randint(-0x1000000, 0x1000000)) & M32
        elif mode < 0.55:
            tx = (sx + rnd.randint(-0xFFFF, 0xFFFF)) & M32; ty = (sy + rnd.randint(-0xFFFF, 0xFFFF)) & M32     # tiny differences
        elif mode < 0.62:
            tx = (sx + 0x80000000) & M32 if rnd.random() < 0.5 else (sx + rnd.randint(-0x20000000, 0x20000000)) & M32
            ty = (sy + rnd.choice([0, 0x80000000, rnd.randint(-0x20000000, 0x20000000)])) & M32
        else:
            tx = (sx + rnd.randint(-0x1800000, 0x1800000)) & M32; ty = (sy + rnd.randint(-0x1200000, 0x1200000)) & M32
        m.poke(e + 0x114, tx); m.poke(e + 0x118, ty)
    for i in range(0, nsl + 1):
        if rnd.random() < 0.6:
            m.poke(ent(i) + 0xCC, rnd.getrandbits(32)); m.poke(ent(i) + 0xD0, rnd.getrandbits(32))
    if rnd.random() < 0.1: count = max(count, rnd.randint(0, 11))
    m.poke(0x80134360, count)
    return sp, typ, self_slot, nsl


def run_vector_c65(B, rnd):
    m = B.m
    sp, typ, self_slot, nsl = build_c65_world(m, rnd, B)
    B.writes.clear()
    pre = bytearray(m.ram)
    unin0 = len(m.uninit_reads)
    m.call(0x8007AF20, sp)
    post = bytearray(m.ram)
    # normalise: stack, the result arrays of the query (0x800CC058..), keep entity table + everything else
    return sp, pre, post


def apply(pre, O):
    exp = bytearray(pre)
    for a, v in O.wr.items(): exp[a & 0x1FFFFFFF] = v
    return exp


def norm(buf):
    buf[0x1FF000:0x1FFF00] = bytes(0xF00)
    buf[0xCC058 & 0x1FFFFF:(0xCC058 & 0x1FFFFF) + 0x200] = bytes(0x200)   # query output arrays (0x800CC058, 0x800CC158): internal scratch
    return buf


def main():
    nd = int(sys.argv[1]); nc = int(sys.argv[2]); seed = int(sys.argv[3])
    rnd = random.Random(seed)
    B = Bench()
    m = B.m
    # initialise the bytes of my world as initialised for the shadow
    for lo, hi in ((0x80127000, 0x80128000 + 0x294 * 16), (0x80134000, 0x80135000), (0x800CC000, 0x800CC400), (0x801E0000, 0x801F0000)):
        m.zero(lo, hi - lo)
    bad = 0; stats = collections.Counter()
    drv_vecs = []
    for i in range(nd):
        ok, info, pre, extra = run_vector_driver(B, rnd)
        stats['drv_' + ('ok' if ok else 'BAD')] += 1
        stats['drv_phase_%s' % info['phase']] += 1
        stats['drv_ret_%d' % info['ret']] += 1
        if info['n_eff']: stats['drv_with_cancel'] += 1
        if not ok:
            bad += 1
            if bad < 6: print('DRIVER MISMATCH', i, info)
        drv_vecs.append((pre, extra))
    c65_vecs = []
    nwr = 0
    for i in range(nc):
        sp, pre, post = run_vector_c65(B, rnd)
        P = Pre(pre); O = Out()
        c65_model(P, O, sp)
        exp = norm(apply(pre, O)); po = norm(bytearray(post))
        ok = bytes(exp) == bytes(po)
        stats['c65_' + ('ok' if ok else 'BAD')] += 1
        if any(O.wr): stats['c65_push_written'] += 1
        c65_vecs.append((pre, sp, bytes(po)))
        if not ok:
            bad += 1
            if bad < 12:
                d = [hex(0x80000000 + j) for j in range(0x200000) if exp[j] != po[j]][:6]
                print('C65 MISMATCH', i, d)
    print(dict(stats))
    print("TOTAL MISMATCHES", bad)
    import pickle
    pickle.dump((drv_vecs, c65_vecs), open(os.path.join(HERE, 'myvecs_%d.pkl' % seed), 'wb'))


if __name__ == '__main__':
    main()
