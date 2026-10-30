"""check_uninit.py - the oracle machine records every read of an uninitialised byte (machine.uninit_reads).  Zero is required for a key.  This runs the representative key of each family and prints the count (and the first entries if any)."""
import sys
import r2lib as L
from r2lib import *
import r2_bean as B
import r2_grass as GR
import r2_rock as RK
import r2_lid as LD
holder = []
def keep(m):
    holder.append(m)
def report(name):
    m = holder[-1]
    u = m.uninit_reads
    print('%-52s uninit_reads: %d distinct (pc, addr, size)%s' % (name, len(u), '' if not u else ' FIRST: ' + str(sorted(u.items())[:5])))
B.run((540, 472), (540, 552), (540, 552), quiet=True, out=lambda l: None, post_world=keep); report('bean main (hero N)')
B.run((420, 552), (540, 552), (540, 552), quiet=True, out=lambda l: None, post_world=keep); report('bean hero W')
B.run((540, 472), (540, 552), (573, 552), quiet=True, out=lambda l: None, post_world=keep); report('bean edge dx+33')
B.run((540, 472), (540, 552), (540, 552), quiet=True, out=lambda l: None, post_world=keep, seed_before_bean=0x35E36190); report('bean main, creation word 35E36190')
GR.run((780, 696), (684, 696), seed=0x12345679, out=lambda l: None, post_world=keep); report('grass seed 12345679 hero 780')
GR.run((780, 696), (684, 696), seed=0x12345678, out=lambda l: None, post_world=keep, others=True); report('grass seed 12345678 hero 780 + real placements')
RK.run(300, out=lambda l: None, post_world=keep, walk=[(320, 326, 'left')]); report('rock 300 + walk')
RK.run(316, out=lambda l: None, post_world=keep); report('rock 316')
RK.run(324, out=lambda l: None, post_world=keep, hp0=5); report('rock 324 hp 5')
m, cells = make_world(14, (100, 100), 'down', indices=(1, 2, 243) + LOOT)
lid = spawn_page(m, 0, 243, 476, 180, 80); b = spawn_page(m, 0, 2, 476, 190, 80); m.poke(b + 0x274, 2); pad = W.Pad()
for k in range(1, 41):
    m.tick_no = k; W.tick(m, pad, 0, check_pad=False)
holder.append(m); report('lid control (bomb 10 px south)')
