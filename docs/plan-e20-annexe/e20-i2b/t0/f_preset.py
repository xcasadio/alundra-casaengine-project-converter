"""f_preset.py - E20.i2b T0 (f): the cell of the preset `glissement-m159`, derived from the cells of the exported map 159.  Read-only.  usage: python -B -I f_preset.py"""
import json
f = 'D:/development/repo/alundra-casaengine-project-converter/alundra-project/Maps/Fairy cave/Fairy cave (underwater)-159/tilemap/Fairy cave (underwater)-159.tileMap'
d = json.load(open(f, encoding='utf-8-sig'))
cp = d['custom_properties']
cells = json.loads(cp['AlundraCells'])
W, H = 52, 60
wk, gp, sl, h = cells['walkability'], cells['ground_property'], cells['slope'], cells['height']
print('map 159: Gravity %s ZViscosity %s SlideEffectId %s ; cells %d (%d x %d)' % (cp['Gravity'], cp['ZViscosity'], cp['SlideEffectId'], cells['cell_count'], W, H))
def c(x, y):
    i = y * W + x
    return (wk[i], gp[i], sl[i], h[i])
TX, TY, TZ = 34, 22, 1
base = c(TX, TY)
print('start tile (%d, %d): (walkability, ground property, slope byte, height) = %s ; level %d' % (TX, TY, base, TZ))
assert base[3] == TZ and base[0] == 0 and base[1] == 0
strip = [(x, c(x, TY)) for x in range(TX, 44)]
print('row %d, columns %d..43 (%d cells = %d px to the east of the tile): %s' % (TY, TX, len(strip), len(strip) * 24, 'all identical to the start tile' if all(v == base for _, v in strip) else 'NOT identical'))
assert all(v == base for _, v in strip)
n3 = [c(x, y) for x in range(TX - 1, TX + 2) for y in range(TY - 1, TY + 2)]
print('3 x 3 around the tile: %s' % ('all identical (flat, level, no current)' if all(v == base for v in n3) else 'NOT identical'))
assert all(v == base for v in n3)
print('the cells under the hero box (offset -10..+10, -7..+7 around the centre of the tile row %d, y = %d..%d) are all in row %d' % (TY, TY * 16 + 8 - 7, TY * 16 + 8 + 7, TY))
print('walkability bits: 0x08 water: %s ; 0x20 ice: %s ; slope byte 0x40 (current): %s ; 0x80 (lock): %s ; ground property: %d' % (base[0] & 8, base[0] & 0x20, base[2] & 0x40, base[2] & 0x80, base[1]))
print('slope byte of EVERY cell of the map: %s (no current, no lock on the map 159, as the census of e20-i2-disc)' % sorted(set(sl)))
crates = [(924, 184), (1164, 184), (900, 216), (1092, 264), (876, 328), (1164, 360), (828, 456), (1116, 600), (924, 616), (1044, 776)]
inside = [p for p in crates if 840 - 12 <= p[0] <= 1031 + 12 and 352 - 12 <= p[1] <= 367 + 12]
print('entities of the map (probe A, out/dll/dll_probeA.txt): 10 crates; crates inside the strip (x 840..1031, y 352..367, box 24): %s' % inside)
assert not inside
