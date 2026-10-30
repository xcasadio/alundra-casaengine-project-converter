"""m10_sword.py - h3e-r2-m10, (a): a SWORD swing of the hero whose stored sword box overlaps the 0x95 rectangle of the rock (216..288, 416..464, z 0..72 px) of the map 10.

The integrated world (rock block + its REAL program C[75] run by the REAL runner, 22 map events, flags 215 and 712).  The hero stands at (HX, HY) facing DIR, still ; pad: nothing for the ticks 1..SQ-1, Square at tick SQ (the sword).
Per tick, after the tick: the hero's current animation, the frame-box pointer (+0x1D4), the attack pointer (+0x1C8) and its attribute byte, the STORED box (+0x1FC.. +0x21C, px), the Result of the rock program, and a
COUNTERFACTUAL call of the real 0x800407C0 on the same state with the nibble byte of the type index 3 (0x80098FA7, = 4) poked to the nibble of the sword attribute and restored at once: if it returns 1 then the swing
passes EVERY filter and the overlap but the nibble.  The counterfactual call writes only the scratch Result word (never the run).
usage: python -B m10_sword.py HX HY DIR [sq=4] [tmax=60]
"""
import sys
from m10run import *
import k_rock95 as R95

args = sys.argv[1:]
HX, HY, DIR = int(args[0]), int(args[1]), args[2]
opt = dict(a.split('=') for a in args[3:])
SQ = int(opt.get('sq', 4))
TMAX = int(opt.get('tmax', 60))
NIB_ADDR = 0x80098FA4 + 3

run = Run(HX, HY, DIR, flags=(215, 712), events=True)
m = run.m
blk = run.blk
op = R95.OPERANDS[10]
for i, v in enumerate(op + [0xFF]):
    m.poke8(R95.PROG + i, v)
m.zero(R95.STATE, 0x40)
RECT = dict(x0=op[1] * 24, y0=op[2] * 16, z0=op[3] * 16, sx=op[4] * 24, sy=op[5] * 16, sz=op[4] * 24)
print('rectangle: origin (%d, %d, %d) size %d x %d x %d px ; hero (%d, %d) facing %s ; Square at tick %d' % (RECT['x0'], RECT['y0'], RECT['z0'], RECT['sx'], RECT['sy'], RECT['sz'], HX, HY, DIR, SQ))
nib_orig = m.peek8(NIB_ADDR) if hasattr(m, 'peek8') else m.ram[NIB_ADDR & 0x1FFFFFFF]
print('nibble byte of the type index 3 at %08x = %d' % (NIB_ADDR, nib_orig))
hits = []
first_box = None
for t in range(1, TMAX + 1):
    h = G.SQUARE if t == SQ else 0
    row = run.step(h)
    box_on = m.peeks(HERO + 0x1D4)
    atkp = m.peek(HERO + 0x1C8)
    attr = m.ram[atkp & 0x1FFFFFFF] if atkp else None
    stored = tuple(m.peeks(HERO + o) / 65536.0 for o in (0x1FC, 0x200, 0x204, 0x214, 0x218, 0x21C))      # x, y, z, width-1, depth-1, height-1 in px (raw, tail of the sizes: stored as size - 1 raw)
    # counterfactual call
    cf = None
    if box_on and atkp and attr:
        m.poke8(NIB_ADDR, attr & 0xF)
        m.poke(R95.PCCELL, R95.PROG)
        m.poke(R95.STATE + 0x2C, 0xDEAD)
        m.call(0x800407C0, blk, blk, R95.PCCELL, R95.STATE)
        cf = m.peek(R95.STATE + 0x2C)
        m.poke8(NIB_ADDR, nib_orig)
    # reference call (nibble 4, untouched) on the same state
    m.poke(R95.PCCELL, R95.PROG)
    m.poke(R95.STATE + 0x2C, 0xDEAD)
    m.call(0x800407C0, blk, blk, R95.PCCELL, R95.STATE)
    ref = m.peek(R95.STATE + 0x2C)
    if box_on and first_box is None:
        first_box = t
    if box_on or t <= SQ + 1:
        print('t%02d hero anim %d  box_on %s attack_ptr %s attr %s stored box x %.2f y %.2f z %.2f  +w %.2f +d %.2f +h %.2f | program Result %d | real 0x95 as is: %s ; with the nibble poked to the attribute nibble: %s' % (
            t, row['hanim'], 'yes' if box_on else 'no', hex(atkp) if atkp else '0', attr, stored[0], stored[1], stored[2], stored[3], stored[4], stored[5], row['res'], ref, cf))
        if box_on:
            hits.append((t, stored, ref, cf, row['res']))
print('first tick with the frame box on: %s' % first_box)
print('ticks with a box: %d ; as-is results %s ; counterfactual results %s ; program Result %s' % (len(hits), sorted(set(h[2] for h in hits)), sorted(set(h[3] for h in hits)), sorted(set(h[4] for h in hits))))
print('rock program pc offset at the end: %d (6413 = running the 0x95 loop) ; block z %.2f ; uninitialised reads %d' % (run.rows[-1]['bpc'], run.rows[-1]['bkz'], len(m.uninit_reads)))
