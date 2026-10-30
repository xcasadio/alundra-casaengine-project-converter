"""k_child.py - h3e reading, arc 1b / 2b: where and when the child of a secret rock lands.  The REAL cell field of the map (data-extracted/data/map_N.json: height byte, slope, walkability, ground property) is written into the oracle's tile
table; the child (the global sprite 100 for the map 10, 115 for the map 14: the pickups of the items 0x46 and 0x55) is born by the real SpawnWarpEntity at the position the opcode 0x8B gives it - the position of the block that runs
the program (record 104 / record 14: x = XPos * 12 + 12, y = YPos * 8 + 8, z = Height << 19 raw) + the offsets 0 -, then the three opcodes that follow are applied as the binary does:
  0x5B [137, 1, 96]  : TargetAnimation = 1 and TargetDirection = the REAL resolver 0x8003CFC8 (entity, 96)  (96 = mode 3: the direction TOWARD THE HERO, 0x8003D034), 
  0x5E [137, 0, 32]  : ForceZ = 0x200000,
  0x8D [137]         : polled every tick: Result 1 when PosZ <= TerrainHeight + 1 (raw), then 0x59 [137, 0]: TargetAnimation = 0.
The hero stands at (HX, HY) (harness write).  usage: python -B k_child.py MAP HX HY [quiet]"""
import sys, json, os
import h3_game as G
from h3_game import *
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'h3critic', 'run'))
from my_maps import DATA

mapid, HX, HY = int(sys.argv[1]), int(sys.argv[2]), int(sys.argv[3])
quiet = 'quiet' in sys.argv
BLOCK = {10: (20, 54, 4, 100), 14: (18, 50, 9, 115)}[mapid]          # the Height here is the height byte of the rock cells under the block (the block has Gravity set by its own program C: it rests ON the rock, z = byte << 20 + 1)          # XPos, YPos of the block record (104 of map 10, 14 of map 14), the cell height byte under it, the sprite of the child
d = json.load(open(DATA + 'map_%d.json' % mapid, encoding='utf-8-sig'))
by = {(t['TileX'], t['TileY']): t for t in d['Map']['MapTiles'] if t}


def cells(col, row):
    t = by.get((col, row))
    if not t:
        return (0, 0, 0, 0)
    return (t['Height'], t['Slope'], t['Walkability'], t['GroundProperty'])


xp, yp, hh, spr = BLOCK
X, Y, Z = xp * 12 + 12, yp * 8 + 8, (hh << 20)
m, STATS = G.make(None, hero_px=(HX, HY), cells=cells, indices=(1, 2, spr))
hz = (cells(HX // 24, HY // 16)[0] << 20)
m.poke(HERO + 0x11C, hz + 1)
e = G.spawn_global(m, spr, X, Y, Z + 1)
assert e
print('map %d: block at (%d, %d, z %.1f px), child sprite %d: slot %#x, tile (%d, %d) height byte %d ; hero at (%d, %d, z %.1f)' % (
    mapid, X, Y, Z / 65536, spr, e, X // 24, Y // 16, cells(X // 24, Y // 16)[0], HX, HY, hz / 65536))
pad = W.Pad()
m.tick_no = 0
dirv = m.call(0x8003CFC8, e, 96) & 0xFFFFFFFF                     # the real resolver, mode 3
m.poke(e + 0x88, 1)
m.poke(e + 0x8C, dirv)
m.poke(e + 0xB8, 0x200000)
print('0x5B: animation 1, direction %d (resolver 0x8003CFC8 mode 3)  0x5E: ForceZ 0x200000' % dirv)
landed = None
for k in range(1, 200):
    m.tick_no = k
    z = m.peeks(e + 0x11C)
    if landed is None and k > 1 and z <= m.peeks(e + 0x138) + 1:            # 0x8D read at the start of the tick (the events pass), on the state of the end of the previous tick
        landed = k
        m.poke(e + 0x88, 0)                                                  # 0x59 [137, 0]
    W.tick(m, pad, 0, check_pad=False)
    if not quiet and (k <= 3 or (landed and k <= landed + 3) or k % 10 == 0):
        print('k+%3d pos (%.2f, %.2f, %.3f) onground %d terrain %.3f anim %d' % (k, m.peeks(e + 0x114) / 65536, m.peeks(e + 0x118) / 65536, m.peeks(e + 0x11C) / 65536, m.peeks(e + 0x144), m.peeks(e + 0x138) / 65536, m.peeks(e + 0x88)))
    if landed and k > landed + 25:
        break
print('0x8D passes at the events pass of tick k+%s ; at rest: pos (%.2f, %.2f, %.3f), tile (%d, %d), terrain %.1f, status %d' % (
    landed, m.peeks(e + 0x114) / 65536, m.peeks(e + 0x118) / 65536, m.peeks(e + 0x11C) / 65536, m.peeks(e + 0x114) // (24 * 65536), m.peeks(e + 0x118) // (16 * 65536), m.peeks(e + 0x138) / 65536, m.peeks(e + 0x10)))
