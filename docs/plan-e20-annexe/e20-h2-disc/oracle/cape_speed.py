"""control runs: walking (anim 1) east on the D1 field with different cell flags and boots, no cape in use.  Prints ForceX/FinalX after 20 ticks."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import cape_oracle as C
from machine import M32

def run(label, **kw):
    m, meta = C.build(cape=False, **kw)
    rows, sounds = C.run(m, lambda t, p: C.RIGHT, 24, label)
    r = rows[-1]
    print("%-46s anim=%#x finalx=%d posx_delta=%d boots=%d vramor=%#x slope=%d" % (label, r['anim_target'] & M32, r['finalx'], r['posx'] - rows[0]['posx'], r['boots'], r['vramor'] & M32, r['slope']))

run("flat grass (wk 0, gp 0), no boots", sand=False)
run("sand (wk 0x18, gp 6), no boots", sand=True)
run("sand (wk 0x18, gp 6), boots #26", sand=True, boots_item=26)
run("sand (wk 0x18, gp 6), boots #27", sand=True, boots_item=27)
run("sand (wk 0x18, gp 6), boots #28", sand=True, boots_item=28)
run("wk 0x08 only, gp 6, no boots", sand=True, wk=0x08)
run("wk 0x10 only, gp 6, no boots", sand=True, wk=0x10)
run("wk 0x08 only, gp 6, boots #26", sand=True, wk=0x08, boots_item=26)
run("wk 0x18, gp 4 (slope 2), no boots", sand=True, gp=4)
run("wk 0x18, gp 4 (slope 2), boots #26", sand=True, gp=4, boots_item=26)
