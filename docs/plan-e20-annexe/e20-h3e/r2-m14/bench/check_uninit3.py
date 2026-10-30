"""check_uninit3.py - which uninitialised word matters: perturb each of the four sites of the rock key alone (rock x=316, and x=300 + walk), with the fills 0x00 / 0xFF / 0x04 / 0x5A, compare the report with the baseline (the pickup and heal ticks).  Then the 'ordinary play' initialisation (all 11 bytes = 0) : zero uninitialised reads and the output equal to the baseline."""
import sys
import r2lib as L
from r2lib import *
import r2_rock as RK
SITES = {'0x80152F08 (4 bytes; read at 0x80045008, bit 4 of the word)': [0x80152F08 + i for i in range(4)],
         '0x801ECA3C (4 bytes; read at 0x80032B78, game-flag word read before the OR)': [0x801ECA3C + i for i in range(4)],
         '0x801EBBCA (2 bytes; read at 0x800816F0)': [0x801EBBCA + i for i in range(2)],
         '0x801EBB40 (1 byte; read at 0x80081F18 and 0x80082010)': [0x801EBB40]}
def key(x, walk, hp0, post):
    lines = []
    ev = RK.run(x, out=lines.append, post_world=post, walk=walk, hp0=hp0)
    RK.report(ev, x, out=lines.append)
    return tuple(lines), ev
for (x, walk, hp0) in ((316, [], 10), (300, [(320, 326, 'left')], 10), (324, [], 5)):
    base, ev0 = key(x, walk, hp0, None)
    print('== rock x=%d walk=%s hp0=%d : baseline pickup %s heal %s' % (x, walk, hp0, ev0['picked'], ev0.get('heal')))
    for nm, ad in SITES.items():
        for fv in (0x00, 0xFF, 0x04, 0x5A):
            def post(m, ad=ad, fv=fv):
                for a in ad:
                    m.poke8(a, fv)
            try:
                lines, ev = key(x, walk, hp0, post)
            except RuntimeError as e:
                print('   %-78s fill %#04x : CRASH of the emulated code (%s): the byte is read as an index or a pointer, not a flag' % (nm, fv, e))
                continue
            print('   %-78s fill %#04x : %s ; pickup %s heal %s' % (nm, fv, 'IDENTICAL' if lines == base else 'DIFFERENT', ev['picked'], ev.get('heal')))
    holder = []
    def post_all(m):
        holder.append(m)
        for ad in SITES.values():
            for a in ad:
                m.poke8(a, 0)
    lines, ev = key(x, walk, hp0, post_all)
    print('   ordinary-play initialisation (all 11 bytes = 0 written by the harness): %s ; uninit sites %d' % ('IDENTICAL to the baseline' if lines == base else 'DIFFERENT', len(holder[-1].uninit_reads)))
