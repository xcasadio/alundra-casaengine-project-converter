"""control: the speed in the sand states when the hero is put in state 0x22 by hand (poke +0x88 = 0x22, item in use = 0x20) on flat ground / sand, with and without boots."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import cape_oracle as C
from machine import M32

def run(label, hold, n=30, **kw):
    m, meta = C.build(cape=True, **kw)
    # put the hero straight in the resting sand state, as the end of 0x20 leaves it
    m.poke(C.HERO + 0x88, 0x22)
    m.poke(C.ITEM_USE, 0x20)
    pad_hold = hold
    rows, sounds = C.run(m, lambda t, p: pad_hold, n, label)
    r = rows[-1]
    segs = C.segments(rows)
    print("%-52s anim runs=%s finalx=%d finaly=%d boots=%d vramor=%#x slope=%d item=%#x" % (label, ['%#x:%d-%d' % (s[2] & M32, s[0], s[1]) for s in segs], r['finalx'], r['finaly'], r['boots'], r['vramor'] & M32, r['slope'], r['item'] & M32))

run("flat grass, no boots, RIGHT", C.RIGHT, sand=False)
run("flat grass, boots #26, RIGHT", C.RIGHT, sand=False, boots_item=26)
run("sand, no boots, RIGHT", C.RIGHT, sand=True)
run("sand, boots #26, RIGHT", C.RIGHT, sand=True, boots_item=26)
run("sand, boots #28, RIGHT", C.RIGHT, sand=True, boots_item=28)
run("sand, no boots, RIGHT+CROSS", C.RIGHT | C.CROSS, sand=True)
run("sand, boots #26, RIGHT+CROSS", C.RIGHT | C.CROSS, sand=True, boots_item=26)
run("flat grass, no boots, RIGHT+CROSS", C.RIGHT | C.CROSS, sand=False)
