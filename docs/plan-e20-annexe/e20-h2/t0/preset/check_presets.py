"""E20.h2 T0 (e): the cells of the presets of the cape. For each (map, col, row, height): the 3x3 cells around the preset cell must be sand (ground property bits 1..3 = 3, walkability 0x18), flat (slope byte 4), at the height of the preset, with no current (octet 2 bits 0xC0 -> the 'flags' word bits 0x40000/0x80000 of the map record are not exposed here: the ground property gp and the Flags word are printed). Reads data-extracted/data/map_N.json, writes nothing."""
import json, sys
P = 'D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/map_%d.json'
PRESETS = [(402, 9, 16, 1), (450, 20, 46, 2), (19, 44, 40, 2), (26, 7, 34, 1), (406, 12, 10, 1), (19, 46, 30, 2)]
for mid, col, row, hb in PRESETS:
    d = json.load(open(P % mid, encoding='utf-8'))
    W = d['Map']['Width']; t = d['Map']['MapTiles']
    bad = []
    flags = set()
    for r in range(row - 1, row + 2):
        for c in range(col - 1, col + 2):
            x = t[r * W + c]
            sand = ((x['GroundProperty'] << 8) & 0xE00) >> 9 == 3 and x['Walkability'] == 0x18
            flat = x['Slope'] == 4
            lvl = x['Height'] == hb
            flags.add(x['Flags'])
            if not (sand and flat and lvl):
                bad.append((c, r, x['Height'], x['Slope'], x['Walkability'], x['GroundProperty']))
    print('map %d preset (%d,%d,%d): 3x3 not (sand, flat, level): %s ; Flags words in the 3x3: %s ; centre gp=%d Flags=%#x' % (
        mid, col, row, hb, bad if bad else 'none', sorted(hex(f) for f in flags), t[row * W + col]['GroundProperty'], t[row * W + col]['Flags']))
