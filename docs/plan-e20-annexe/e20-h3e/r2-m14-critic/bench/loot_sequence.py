"""loot_sequence.py - the Beannoids of the map 14 created in the order of their records 0..6 by the REAL SpawnWarpEntity from the generator word 0xB017C93D (the word of the executable image and of GameRandom.InitialSeed / ArcRun.ResetAll):
the oracle's creation rolls (+0x3C, draws) must equal the prediction of lootmodel (record 1 = 0x47)."""
import r2lib as L
from r2lib import *
import lootmodel as LM
S0 = 0xB017C93D
m, cells = make_world(14, (540, 472), 'down')
Z.install_map_record(m)
m.poke(RNG, S0)
ps = [p for p in placements() if p['idx'] == 79]
s = S0
out = []
for p in ps:
    before = m.peek(RNG)
    e = spawn_page(m, 1, Z.IDX, p['x'], p['y'], p['h8'] * 8)
    after = m.peek(RNG)
    item = m.peeks(e + 0x3C)
    mi, ms, mn = LM.roll(0xFC, s)
    s = ms
    out.append('record %d at (%d, %d, z %d): word %08X -> %08X, %d draw(s), content +0x3C = %#04x (%s) | model: %#04x, %d draw(s), word %08X | %s' % (
        p['rec'], p['x'], p['y'], p['h8'] * 8, before, after, draws(before, after), item, ('sprite type %d' % (item + 0x1E)) if item else 'no drop', mi, mn, ms, 'EQUAL' if (item == mi and after == ms) else 'DIFFERENT'))
print('\n'.join(out))
