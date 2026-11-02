"""h3d_m144_raw.py (DIAGNOSTIC: the z of the hero and of the pot in raw 16.16 units, to read the rounding of the 4th decimal) from h3d_m144_full.py (E20.h3d T0 bis (a0), revision 1.3) - a copy of h3d_m144.py WITHOUT the filter t >= 95 and WITHOUT the print at the sole change: one line per tick from the t1. h3d_m144.py - E20.h3d T0 (b), FOR THE RECIPE ONLY (the oracle of no test): the sequence of the preset `haricots-m144` on the oracle with the REAL cells of the map 144 around the pot (11, 15) and the ledge (10..13, 14), no write of the hero's position after the start.
The real cells of `data-extracted/data/map_144.json` (Map.MapTiles: Height, Slope, Walkability low byte, GroundProperty) are written to the cell table of the oracle (h3_game.set_cells); the real pot (record 153) is installed and born as in h3c_p2.py at the pixel centre of the tile (11, 15), z = the level 1 (16 px).
The hero stands at the pixel centre of the tile (11, 17) (the cell of the preset), z 16, facing up (0x10 poked: a save carries no direction, the pad is the only way in the game), the beans in the hands at the tick 4 (Circle), thrown at the tick 50 (Square). The pot wakes (the bean lands at t70).
Then the pad: UP is held from `up0` to `jump+7` and CROSS is pressed at `jump` (the climb onto the pot: the pot is a wall for a hero on the ground); once on the pot the hero waits (no direction), then at `cross2` presses CROSS with UP held until `cross2+hold2` (the great jump to the north).
usage (from the crun folder of a copy of the oracle, python -B -I through L.py):  h3d_m144.py <up0> <jump> <cross2> <hold2> <nticks> [nowake]
Prints, for every tick from 95 where a watched value changes: the hero (animation asked, x, y, z, ForceZ, ground flag +0x144, support +0x12C) and the pot (animation asked, z, ForceZ), the sounds."""
import json
import sys
import h3_game as G
import world as W
import bank
from machine import M32

MAPJSON = r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/map_144.json"
MAPPAGE = 0x80126E70
up0, jump, cross2, hold2, nticks = [int(x) for x in sys.argv[1:6]]
wake = not (len(sys.argv) > 6 and sys.argv[6] == 'nowake')   # nowake: no Circle, no Square: the pot stays dormant (the control: the jump from the dormant pot)
HX, HY = 11 * 24 + 12, 17 * 16 + 8
POTX, POTY = 11 * 24 + 12, 15 * 16 + 8
LEVEL = 1

d = json.load(open(MAPJSON, encoding='utf-8-sig'))
TILES = d['Map']['MapTiles']


def cells(col, r):
    c = TILES[r * 52 + col]
    return (c['Height'], c['Slope'], c['Walkability'] & 0xFF, c['GroundProperty'])


m, STATS = G.make(0x1F, hero_px=(HX, HY), hero_dir=0x10, cells=cells)
HEROP = G.HERO
m.poke(HEROP + 0x11C, (LEVEL * 16) << 16)
rec = d['SpriteInfo']['SpriteRecords'][153]
base = 0x801C8000
bank.install(m, base, base, rec)
PT = 0x801EB000
m.zero(PT, 256 * 4)
m.poke(PT + 4 * 153, base)
m.poke(MAPPAGE + 0xC, PT)
m.poke(MAPPAGE + 0x10, 256)
sp = 0x801FFF00
m.poke(sp + 0x10, POTY << 16)
m.poke(sp + 0x14, (LEVEL * 16) << 16)
m.poke(sp + 0x18, 0)
pot = m.call(0x80039F58, HEROP, 1, 153, POTX << 16) & M32
assert pot, 'the pot was not born'


def holds(t):
    h = 0
    if wake and t == 4:
        h |= G.CIRCLE
    if wake and t == 50:
        h |= G.SQUARE
    if up0 <= t <= jump + 7:
        h |= W.UP
    if t == jump:
        h |= W.CROSS
    if cross2 <= t <= cross2 + hold2:
        h |= W.UP
    if t == cross2:
        h |= W.CROSS
    return h


def pk(a):
    return m.peeks(a)


r = G.Run(m, holds)
print('=== h3d_m144 %s up0=%d jump=%d cross2=%d hold2=%d: real cells of the map 144, hero at the tile (11, 17) pixel (%d, %d) z %d, pot at (%d, %d) z %d' % ('wake' if wake else 'nowake', up0, jump, cross2, hold2, HX, HY, LEVEL * 16, POTX, POTY, LEVEL * 16))
prev = None
for _ in range(nticks):
    r.step(1)
    t = r.t
    hs = 'H ta=%#x x=%.3f y=%.3f z=%d fz=%d gnd=%d sup=%#x' % (pk(HEROP + 0x88), pk(HEROP + 0x114) / 65536, pk(HEROP + 0x118) / 65536, pk(HEROP + 0x11C), pk(HEROP + 0xB8), pk(HEROP + 0x144), m.peek(HEROP + 0x12C))
    ps = 'P ta=%d z=%d fz=%d' % (pk(pot + 0x88), pk(pot + 0x11C), pk(pot + 0xB8))
    js = [(j[1], j[2]) for j in r.js if j[0] == t and j[1] == 'sound' and j[2] != 0]
    key = (hs, ps, tuple(js))
    if True:
        print(' t%3d hold=%#06x %s | %s %s' % (t, holds(t), hs, ps, js if js else ''))
    prev = key
