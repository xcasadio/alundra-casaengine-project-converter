"""mymut.py - critic of h4e2: MY mutants of MY models against MY vectors recorded on the real code.  python -B mymut.py ND NC SEED"""
import sys, os, random, collections, pickle
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import myvec as V
from myvec import *

nd = int(sys.argv[1]); nc = int(sys.argv[2]); seed = int(sys.argv[3])
rnd = random.Random(seed)
B = V.Bench(); m = B.m
for lo, hi in ((0x80127000, 0x80128000 + 0x294 * 16), (0x80134000, 0x80135000), (0x800CC000, 0x800CC400), (0x801E0000, 0x801F0000)):
    m.zero(lo, hi - lo)
drv = []; c65 = []
for i in range(nd):
    ok, info, pre, extra = V.run_vector_driver(B, rnd)
    assert ok, info
    drv.append((pre, extra))
for i in range(nc):
    sp, pre, post = V.run_vector_c65(B, rnd)
    c65.append((sp, pre, bytes(V.norm(bytearray(post)))))
print("recorded", len(drv), len(c65), "uninit reads:", len(m.uninit_reads))


def drv_equal(vec, mut):
    pre, (spawn_ret, eff_rets, phase, ret, spawns, effects, post) = vec
    P = Pre(pre); O = Out()
    mret = driver_model(P, O, spawn_ret, eff_rets, mut)
    exp = bytearray(pre)
    for a, v in O.wr.items(): exp[a & 0x1FFFFFFF] = v
    exp[0x1FF000:0x1FFF00] = bytes(0xF00)
    po = bytearray(post); po[0x1FF000:0x1FFF00] = bytes(0xF00)
    return bytes(exp) == bytes(po) and mret == ret and O.spawns == spawns and O.effects == effects


def c65_equal(vec, mut):
    sp, pre, post = vec
    P = Pre(pre); O = Out()
    c65_model(P, O, sp, mut)
    exp = V.norm(V.apply(pre, O))
    return bytes(exp) == post


DRV_MUT = [
    ('D01 guard ignores slope 4', dict(noslope=1)),
    ('D02 phase 1 ignores the identity', dict(ident_ignored=1)),
    ('D03 phase 1 identity inverted', dict(ident_inv=1)),
    ('D04 phase 0 holds on 0x32 instead of 0x33', dict(hold_anim=0x32)),
    ('D05 pointer kept only if non-null', dict(ptr_after_null=1)),
    ('D06 null birth answers 0', dict(null_ret0=1)),
    ('D07 spawn sprite 23', dict(sprite=23)),
    ('D08 spawn Z + 1', dict(dz=1)),
    ('D09 phase 2 guarded', dict(phase2_guard=1)),
    ('D10 phase 2 answer inverted', dict(phase2_inv=1)),
    ('D11 end animation 0x33 instead of 0x34', dict(end_anim=0x33)),
    ('D12 phase 1 without guard', dict(phase1_no_guard=1)),
    ('D13 guard lets 0x34 pass (3 values)', dict(guard_ge3=1)),
    ('D14 guard answers 0 after the cancel', dict(guard_ret0=1)),
    ('D15 identity not stored', dict(ident_not_stored=1)),
    ('C01 cancel: 15 effects', dict(n=15)),
    ('C02 cancel: effect id 19', dict(eid=0x13)),
    ('C03 cancel: variant 2', dict(var=2)),
    ('C04 cancel: third draw unconditional', dict(nocond=1)),
    ('C05 cancel: r1 on 16', dict(m1=0x10)),
    ('C06 cancel: r2 mult 0x600000', dict(mulz=0x600000)),
    ('C07 cancel: type 0x19', dict(type=0x19)),
    ('C08 cancel: requires status 3', dict(stat_req=3)),
    ('C09 cancel: new status 4', dict(stat_new=4)),
    ('C10 cancel: block word kept', dict(keep_block=1)),
    ('C11 cancel: count exclusive', dict(count_excl=1)),
    ('C12 cancel: count inclusive (+1 slot)', dict(incl=1)),
    ('C13 cancel: force shift 8', dict(fsh=8)),
    ('C14 cancel: tables X/Y swapped', dict(swap_tabs=1)),
    ('C15 cancel: z offset 0x7FFF', dict(zoff=0x7FFF)),
    ('C16 cancel: effect Z without the base', dict(no_z_base=1)),
    ('C17 cancel: X/Y of the effect swapped', dict(swapxy_fx=1)),
    ('C18 cancel: generator state not written back', dict(kill_rng=1)),
]
C65_MUT = [
    ('H01 window X +1 raw', dict(wx=0x1400001)),
    ('H02 window X -1 raw', dict(wx=0x13FFFFF)),
    ('H03 window Y +1 raw', dict(wy=0xF00001)),
    ('H04 window Y -1 raw', dict(wy=0xEFFFFF)),
    ('H05 non strict window', dict(nonstrict=1)),
    ('H06 dx/dy swapped', dict(swapxy=1)),
    ('H07 abs without the wrap of 0x80000000', dict(abs_python=1)),
    ('H08 stop at the first candidate out of window', dict(stop_at_first_out=1)),
    ('H09 push every in-window candidate', dict(push_all=1)),
    ('H10 index offset 0x13', dict(off=0x13)),
    ('H11 index offset 0x15', dict(off=0x15)),
    ('H12 index offset 0x10', dict(off=0x10)),
    ('H13 index inverted', dict(inv_dir=1)),
    ('H14 cos/sin swapped', dict(swap_cs=1)),
    ('H15 factor 2 instead of 3', dict(fx=2)),
    ('H16 factor 4 instead of 3', dict(fx=4)),
    ('H17 shift X 7', dict(sx=7)),
    ('H18 shift X 9', dict(sx=9)),
    ('H19 shift Y 8', dict(sy=8)),
    ('H20 shift Y 10', dict(sy=10)),
    ('H21 mask 5', dict(mask=5)),
    ('H22 mask 8', dict(mask=8)),
    ('H23 type nibble 3 bits', dict(type7=1)),
    ('H24 query bound inclusive', dict(incl=1)),
    ('H25 sort from 2 results (the corrected mode)', dict(sort_thr=2)),
    ('H26 query ignores +0x1D0', dict(no_1d0=1)),
    ('H27 query ignores +0x1CC', dict(no_1cc=1)),
    ('H28 query ignores the hit-animation byte', dict(no_b4=1)),
    ('H29 query ignores the blocked word +0x20', dict(no_block=1)),
    ('H30 query only status 2', dict(only2=1)),
    ('H31 push accumulated (+=) instead of assigned', dict(accum=1)),
    ('H32 push of the other candidates cleared', dict(clear_others=1)),
]
res = []
for name, mut in DRV_MUT:
    kills = [i for i, v in enumerate(drv) if not drv_equal(v, mut)]
    res.append((name, len(kills), kills[:3]))
for name, mut in C65_MUT:
    kills = [i for i, v in enumerate(c65) if not c65_equal(v, mut)]
    res.append((name, len(kills), kills[:3]))
alive = [r for r in res if r[1] == 0]
for r in res: print("%-52s killed by %5d vectors %s" % (r[0], r[1], r[2]))
print("MUTANTS", len(res), "killed", len(res) - len(alive), "alive", [a[0] for a in alive])
# sanity: the unmutated models equal on every vector
print("unmutated drv equal:", all(drv_equal(v, {}) for v in drv), "c65 equal:", all(c65_equal(v, {}) for v in c65))
print("c65 vectors with a push:", sum(1 for sp, pre, post in c65 if any(True for _ in [0]) and (lambda O: (c65_model(Pre(pre), O, sp) or True) and bool(O.wr))(Out())))
