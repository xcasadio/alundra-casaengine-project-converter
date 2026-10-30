"""c_create_census.py OUT - critic: the generator draws made AT THE CREATION (SpawnWarpEntity -> InitializeEntity -> 0x80032A40) of each of the 25 placements of the map 14, one world per placement, generator at 0xB017C93D before the spawn
(the records 10, 21, 22, 23, 24 that the report leaves out of its 'real placements' are included).  Content word +0x3C afterwards."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'bench'))
import r2lib as L
from r2lib import *
out = []
ps = placements()
glob = sorted({p['idx'] for p in ps if p['idx'] not in MAP_RECORD_IDX})
for p in ps:
    m, cells = make_world(14, (540, 472), 'down', indices=(1, 2, 25) + LOOT + tuple(glob))
    install_map_records(m)
    m.poke(RNG, 0xB017C93D)
    before = m.peek(RNG)
    page = 1 if p['idx'] in MAP_RECORD_IDX else 0
    e = spawn_page(m, page, p['idx'], p['x'], p['y'], p['h8'] * 8, p['dirn'] >> 3)
    after = m.peek(RNG)
    out.append('record %2d sprite idx %3d (%s) at (%4d, %4d, z %3d): spawn %s ; draws at creation %d ; content +0x3C = %#x' % (p['rec'], p['idx'], 'map page' if page else 'global', p['x'], p['y'], p['h8'] * 8, 'ok' if e else 'FAILED', draws(before, after), m.peeks(e + 0x3C) if e else -1))
open(sys.argv[1], 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n')
print('\n'.join(out))
