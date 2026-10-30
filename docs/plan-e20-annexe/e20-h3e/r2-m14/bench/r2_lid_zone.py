"""r2_lid_zone.py OUT - the zone of the lid 243 (at (476, 180, z 80), the position after C[2]) against a bomb posed by the interface (fuse 2): the bomb is lifted onto the wall of the row 10 (height byte 18) when its footprint touches it, so the scan runs on the row y = 190 (dy = +10):
X scan: bomb at (476 + dx, 190), dx = -60..60 ; Y scan: bomb at (476, 180 + dy), dy = 3..30 and the north side (dy < 3 = lifted onto the wall, listed for the record)."""
import sys
import r2_lid as LD
lines = []
res = {}
for dx in range(-60, 61):
    r, _, _ = LD.one(dx, 10)
    res[dx] = r
t = [d for d, r in res.items() if r is not None]
lines.append('X scan (dy = +10, bomb y = 190): touched for dx in [%s, %s], count %d' % (min(t) if t else None, max(t) if t else None, len(t)))
lines.append('  first-touch tick (K+n) by dx: ' + ' '.join('%d:%s' % (d, ('K+%d' % r) if r is not None else '-') for d, r in sorted(res.items())))
res2 = {}
for dy in range(-6, 31):
    r, _, _ = LD.one(0, dy)
    res2[dy] = r
t2 = [d for d, r in res2.items() if r is not None]
lines.append('Y scan (dx = 0, bomb y = 180 + dy): touched for dy in [%s, %s], count %d' % (min(t2) if t2 else None, max(t2) if t2 else None, len(t2)))
lines.append('  first-touch tick (K+n) by dy: ' + ' '.join('%d:%s' % (d, ('K+%d' % r) if r is not None else '-') for d, r in sorted(res2.items())))
open(sys.argv[1], 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')
print('\n'.join(lines))
