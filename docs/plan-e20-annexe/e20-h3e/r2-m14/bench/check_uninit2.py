"""check_uninit2.py - for the keys that read uninitialised bytes (grass with an object, rock with a pickup): (1) list every distinct (pc, addr, size) with its count ; (2) perturb those exact bytes (fill 0x00 / 0xFF / 0x04 / 0x5A, written by the harness right after the world is built) and compare the key's measured output with the baseline: an uninitialised read whose value cannot change a measured tick, position, life or object is harmless for the key (it is reported, not hidden)."""
import sys
import r2lib as L
from r2lib import *
import r2_grass as GR
import r2_rock as RK

def addrs_of(u):
    out = set()
    for (pc, a, n), c in u.items():
        for i in range(n):
            out.add(a + i)
    return sorted(out)

def run_family(name, fn, fills):
    holder = []
    def keep(m):
        holder.append(m)
    base = fn(keep, None)
    u = dict(holder[-1].uninit_reads)
    print('== %s : %d distinct sites' % (name, len(u)))
    for (pc, a, n), c in sorted(u.items()):
        print('   pc %#010x reads %d byte(s) at %#010x : %d times' % (pc, n, a, c))
    ad = addrs_of(u)
    for fv in fills:
        def post(m, fv=fv):
            holder.append(m)
            for a in ad:
                m.poke8(a, fv)
        res = fn(post, fv)
        print('   fill %#04x on the %d bytes : %s' % (fv, len(ad), 'IDENTICAL to the baseline' if res == base else 'DIFFERENT: %s vs %s' % (res, base)))
        print('      uninit sites after the fill: %d' % len(holder[-1].uninit_reads))
    return base

def grass(post, fv):
    lines = []
    r = GR.run((780, 696), (684, 696), seed=0x12345679, out=lines.append, post_world=post)
    return (tuple(r['cuts']), tuple((k, b[1], b[4], b[5], b[6]) for k, b in r['births']), r['hurt'], r['hp_end'], tuple(l for l in lines if l.startswith('k')))

def rock(x, walk, hp0=10):
    def f(post, fv):
        lines = []
        ev = RK.run(x, out=lines.append, post_world=post, walk=walk, hp0=hp0)
        RK.report(ev, x, out=lines.append)
        return tuple(l for l in lines if not l.startswith('  hero path') and 'tick' not in l[:0])
    return f

run_family('grass seed 12345679 hero (780, 696)', grass, (0x00, 0xFF, 0x04, 0x5A))
run_family('rock x=300 + walk Left K+74..K+80', rock(300, [(320, 326, 'left')]), (0x00, 0xFF, 0x04, 0x5A))
run_family('rock x=316', rock(316, []), (0x00, 0xFF, 0x04, 0x5A))
run_family('rock x=324 hp 5', rock(324, [], 5), (0x00, 0xFF, 0x04, 0x5A))
