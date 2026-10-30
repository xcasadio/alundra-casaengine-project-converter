"""scan_bean_tiers.py OUT - arc (1): the first-contact tick of the Beannoid (record 1 at (540, 552), z 48) against a bomb posed at (540 + dx, 552 + dy), hero north (540, 472): east offsets dx = 0..36 (dy = 0), west dx = -36..0, south dy = 0..25 (dx = 0).
Each value: 'K+n' (contact), '-' (no contact).  The rings (17, 20, 24, 26) are the tiers of the explosion box."""
import sys
import r2_bean as B
BEAN = (540, 552); H = (540, 472)
def c(dx, dy):
    ev = B.run(H, BEAN, (BEAN[0] + dx, BEAN[1] + dy), quiet=True, out=lambda l: None, nticks=45)
    return ('K+%d' % (ev['contact'] - ev['K'])) if ev['contact'] else '-'
lines = []
lines.append('EAST (bomb east of the Beannoid by dx, dy = 0): ' + ' '.join('%d:%s' % (dx, c(dx, 0)) for dx in range(0, 37)))
lines.append('WEST (bomb west of the Beannoid by dx, dy = 0): ' + ' '.join('%d:%s' % (-dx, c(-dx, 0)) for dx in range(1, 37)))
lines.append('SOUTH (bomb south of the Beannoid by dy, dx = 0): ' + ' '.join('%d:%s' % (dy, c(0, dy)) for dy in range(0, 26)))
open(sys.argv[1], 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')
print('\n'.join(lines))
