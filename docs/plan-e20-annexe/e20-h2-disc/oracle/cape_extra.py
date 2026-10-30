"""cape_extra.py - (1) the dash peak with and without boots, (2) a control lock (the flags word [0x800DC4B8], bits 0x10, as a dialogue or a 'Player lose control' sets them) during the cape,
(3) a jump of the ground (the hero is lifted off the ground by hand) during the cape.  Real passes; every number printed is what the machine does."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import cape_oracle as C
import world as W
from machine import M32

def runp(label, n, pol, hook=None, **kw):
    m, meta = C.build(**kw)
    pad = W.Pad()
    rows = [C.snap(m, 0, 0)]
    for t in range(1, n + 1):
        hold = pol(t, rows[-1])
        if hook:
            hook(m, t)
        m.tick_no = t
        W.tick(m, pad, hold)
        rows.append(C.snap(m, t, hold))
    sounds = {}
    for j in m.journal:
        if j[1] == 'sound':
            sounds.setdefault(j[0], []).append(j[2])
    return m, rows, sounds

# (1) dash peak
def pol_dash(t, prev):
    if t == 1: return C.CIRCLE
    if prev['anim_target'] == 0x22 and t < 80: return C.RIGHT | C.CROSS
    return 0
for boots in (None, 26, 28):
    m, rows, snd = runp('dash', 100, pol_dash, boots_item=boots)
    d = [r for r in rows if r['anim_target'] == 0x24]
    print("dash, boots=%s : first tick %d..%d, finalx peak %d, ticks in 0x24 = %d" % (boots, d[0]['tick'], d[-1]['tick'], max(r['finalx'] for r in d), len(d)))

# (2) control lock during the cape
state = dict(phase=0)
def pol_lock(t, prev):
    if t == 1: return C.CIRCLE
    return 0
def hook_lock(m, t):
    m.poke(0x800DC4B8, 0x10 if 100 <= t < 106 else 0)
m, rows, snd = runp('lock', 130, pol_lock, hook=hook_lock)
for r in rows[98:112]:
    print("lock-run tick %3d anim_target=%#x item=%#x cnt=%d ground=%d" % (r['tick'], r['anim_target'] & M32, r['item'] & M32, r['cnt'], r['ground']))

# (3) the hero lifted off the ground during the cape: ground flag forced to 0 at the physics-free tick 100 (by hand), and ForceZ stays 0
def hook_air(m, t):
    if t == 100:
        m.poke(C.HERO + 0x144, 0)
m, rows, snd = runp('air', 130, pol_lock, hook=hook_air)
for r in rows[98:106]:
    print("air-run  tick %3d anim_target=%#x item=%#x ground=%d posz=%d" % (r['tick'], r['anim_target'] & M32, r['item'] & M32, r['ground'], r['posz']))
