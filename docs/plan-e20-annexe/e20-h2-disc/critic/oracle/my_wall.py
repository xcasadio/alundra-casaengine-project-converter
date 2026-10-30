import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from my_units import *
OUT = 0x80150000
CELLS = 0x80151000
BOOTS = 0x80127000
def wall(cells, heights, z, item, boots=0, flags=0, trans=False):
    w = fresh()
    w.m.ww(ITEM, item); w.m.ww(BOOTS, boots)
    w.m.ww(0x800DC058, 0x80000000 if trans else 0); w.m.ww(0x800DC05C, 0x80000000 if trans else 0)
    e = hero(); e.set32(0x6C, flags); e.set32(0x1E0, z)
    for i in range(4):
        e.set32(0x148+4*i, CELLS+4*i)
        e.set32(0x158+4*i, heights[i])
        w.m.wh(CELLS+4*i, cells[i])
    w.put(0, e)
    for i in range(4): w.m.ww(OUT+4*i, 0)
    r = w.call(WALL, 0, OUT)
    return r, [w.m.rw(OUT+4*i) for i in range(4)]
SAND = 0x0618   # prop 3 (0x600) walkability 0x18
GRASS = 0x0000
DEEP = 0x0800
def show(label, *a, **k):
    r, o = wall(*a, **k)
    print('%-52s -> blocked=%s per-corner=%s' % (label, bool(r), o))
Z = 100
for item in (0, 0x20):
    print('--- item', hex(item))
    show('4 sand, ground=Z-1', [SAND]*4, [Z-1]*4, Z, item)
    show('4 sand, ground=Z-2 (step down)', [SAND]*4, [Z-2]*4, Z, item)
    show('4 sand, ground=Z (higher, equals)', [SAND]*4, [Z]*4, Z, item)
    show('4 sand, ground=Z-1 but one corner Z-17', [SAND]*4, [Z-1,Z-1,Z-1,Z-17], Z, item)
    show('3 sand + 1 grass, all Z-1', [SAND,SAND,SAND,GRASS], [Z-1]*4, Z, item)
    show('3 sand + 1 deep water(0x800), boots 0', [SAND,SAND,SAND,DEEP], [Z-1]*4, Z, item, boots=0)
    show('3 sand + 1 prop7(0xE00), all Z-1', [SAND,SAND,SAND,0xE18], [Z-1]*4, Z, item)
    show('4 grass ground Z-1', [GRASS]*4, [Z-1]*4, Z, item)
    show('4 sand with walk bit 0x40', [SAND|0x40]*4, [Z-1]*4, Z, item)
    show('4 sand: transition shortcut', [GRASS]*4, [Z-1]*4, Z, item, trans=True)
show('item 0x1F (not cape), grass', [GRASS]*4, [Z-1]*4, Z, 0x1F)
