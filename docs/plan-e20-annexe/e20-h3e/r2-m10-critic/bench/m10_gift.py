"""m10_gift.py - h3e-r2-m10, (c): the gift of the bomb by the map event B[8] of the map 10 (REAL 0x8003C510 / 0x8003C67C, REAL flag tests 0x8003DDDC / 0x8003DE6C, REAL 0x82 handler 0x8003FE7C -> 0x80034108 -> 0x80033EC8).
The 22 map events of the map run in the integrated world.  usage: python -B m10_gift.py BAG FLAGS [ticks]   BAG: 0 = no bomb in the bag at the arrival, 1 = the bomb already in the bag (and on the Circle).  FLAGS: e.g. 215,712 (raised flags)
The frame order is the binary's (0x8002E0F8..): the map-event pass of frame n runs BEFORE the tick passes of frame n; frame 1 = the first frame after the arrival."""
import sys
from m10run import *

BAG = int(sys.argv[1])
FLAGS = [int(x) for x in sys.argv[2].split(',') if x and x != '-']      # '-' = no flag raised
NT = int(sys.argv[3]) if len(sys.argv) > 3 else 12
R = Run(156, 440, 'right', flags=FLAGS, events=True, item=0x23 if BAG else None)
m = R.m
print('GIFT bag=%d flags=%s ; hero (156, 440) still ; count of the item 0x23 before frame 1: %d ; equipped item id (stats+0xC): %d ; flags 214..216 (as the binary reads them): %s' % (
    BAG, FLAGS, R.count(0x23), m.peek(R.STATS + 0xC) & 0xFFFF, [get_flag(m, f) for f in (214, 215, 216)]))
print('G712=%d G713=%d G714=%d' % (get_flag(m, 712), get_flag(m, 713), get_flag(m, 714)))
n82 = 0
for t in range(1, NT + 1):
    n0 = len(R.oplog)
    row = R.step(0)
    evs = [(op, a1) for (tt, op, a0, a1) in R.oplog[n0:] if tt == t and (op == 0x82 or (isinstance(op, str) and op.startswith('82:')))]
    c = R.count(0x23)
    if evs or t <= 3 or t == NT:
        print('frame %2d : 0x82 events %s ; count(0x23) after the frame = %d ; equipped item id %d' % (t, [(('0x82' if op == 0x82 else op), 'owner=hero' if a1 == HERO else hex(a1)) for (op, a1) in evs], c, m.peek(R.STATS + 0xC) & 0xFFFF))
print('uninitialised reads: %d' % len(m.uninit_reads))
