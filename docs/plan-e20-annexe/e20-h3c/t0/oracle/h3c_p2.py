"""h3c_p2.py - E20.h3c T0 probe P2 on the oracle: the beans thrown to the NORTH from the tile (11, 16) and from the tile (11, 17) of the map 144, with the REAL pot (record 153 of the map 144, the sprite
record installed by bank.install as scen_beans.make_world does) at its place, tile (11, 15): pixel centre (276, 248), z = the level 1 (16 px); the field is flat at the level 1 (cell height byte 1) everywhere.
The hero stands at the pixel centre of its tile, facing up (0x10), the facing is poked (G.make hero_dir), no direction is held; Circle at the tick 4 (the beans in the hands), Square at the tick 50.
usage (from the crun folder of a copy of the oracle, python -B -I through L.py):  h3c_p2.py <tile row of the hero: 16 or 17> [nopot]
Prints, for every tick where a watched value changes: the beans (status, animation, position, support +0x12C) and the pot (status, animation asked, z), the sounds and the effects."""
import json
import sys
import h3_game as G
import world as W
import bank
from machine import M32

MAPJSON = r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/map_144.json"
MAPPAGE = 0x80126E70

row = int(sys.argv[1])
with_pot = not (len(sys.argv) > 2 and sys.argv[2] == 'nopot')
HX, HY = 11 * 24 + 12, row * 16 + 8
POTX, POTY = 11 * 24 + 12, 15 * 16 + 8
LEVEL = 1


def cells(col, r):
    return (LEVEL, 0, 0, 0)


m, STATS = G.make(0x1F, hero_px=(HX, HY), hero_dir=0x10, cells=cells)
HEROP = G.HERO
m.poke(HEROP + 0x11C, (LEVEL * 16) << 16)
pot = None
if with_pot:
    d = json.load(open(MAPJSON, encoding='utf-8-sig'))
    rec = d['SpriteInfo']['SpriteRecords'][153]
    base = 0x801C8000
    bank.install(m, base, base, rec)
    PT = 0x801EB000
    m.zero(PT, 256 * 4)
    m.poke(PT + 4 * 153, base)
    m.poke(MAPPAGE + 0xC, PT)
    m.poke(MAPPAGE + 0x10, 256)
    pot = G.spawn_global(m, 153, POTX, POTY, LEVEL * 16 * 65536) if False else None
    # the real SpawnWarpEntity on the MAP page (page 1), index 153, as scen_zone.spawn does
    sp = 0x801FFF00
    m.poke(sp + 0x10, POTY << 16)
    m.poke(sp + 0x14, (LEVEL * 16) << 16)
    m.poke(sp + 0x18, 0)
    pot = m.call(0x80039F58, HEROP, 1, 153, POTX << 16) & M32
    assert pot, 'the pot was not born'

holds = lambda t: (G.CIRCLE if t == 4 else 0) | (G.SQUARE if t == 50 else 0)
r = G.Run(m, holds)
last = {}
print('=== P2 oracle: beans thrown north from the tile (11, %d), hero pixel (%d, %d) z %d, pot %s at (%d, %d) z %d' % (row, HX, HY, LEVEL * 16, 'real' if with_pot else 'none', POTX, POTY, LEVEL * 16))
for _ in range(110):
    r.step(1)
    t = r.t
    parts = []
    h = (m.peeks(HEROP + 0x88), m.peek(HEROP + 0x2C), m.peeks(HEROP + 0x180) if False else 0)
    hs = 'H ta=%#x c2c=%#x x=%.1f y=%.1f z=%.2f' % (m.peeks(HEROP + 0x88), m.peek(HEROP + 0x2C), m.peeks(HEROP + 0x114) / 65536, m.peeks(HEROP + 0x118) / 65536, m.peeks(HEROP + 0x11C) / 65536)
    if last.get('h') != hs and (t <= 6 or m.peek(HEROP + 0x2C) != last.get('c2c')):
        parts.append(hs)
    last['h'] = hs
    last['c2c'] = m.peek(HEROP + 0x2C)
    for i in range(1, 40):
        p = W.ent(i)
        st = m.peeks(p + 0x10)
        ty = m.peeks(p + 0x68)
        if st and ty == 1:
            s = G.e_snap(m, p)
            k = (s['st'], s['ta'], s['gr'], s['x'], s['y'], s['z'], s['sup'])
            if last.get(i) != k:
                parts.append('BEAN%d st=%d ta=%d gr=%d aend=%d pos=(%.2f,%.2f,%.2f) sup=%#x' % (i, s['st'], s['ta'], s['gr'], s['aend'], s['x'] / 65536, s['y'] / 65536, s['z'] / 65536, s['sup']))
                last[i] = k
        elif last.get(i) is not None and ty == 1 and not st:
            parts.append('BEAN%d gone' % i)
            last[i] = None
    if pot:
        k = (m.peeks(pot + 0x10), m.peeks(pot + 0x88), m.peeks(pot + 0x11C))
        if last.get('pot') != k:
            parts.append('POT st=%d ta=%d z=%.2f' % (k[0], k[1], k[2] / 65536))
            last['pot'] = k
    js = [j for j in r.js if j[0] == t and j[1] == 'sound' and j[2] != 0]
    if js:
        parts.append('snd ' + ','.join(str(j[2]) for j in js))
    for j in [j for j in r.js if j[0] == t and j[1].startswith('effect_')]:
        parts.append('fx %s %s' % (j[1], list(j[2][:6]) if isinstance(j[2], (list, tuple)) else j[2:]))
    if parts:
        print('t%03d ' % t + ' | '.join(parts))
