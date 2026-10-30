"""drive_grass.py OUTDIR - arc (3) runs: the grass cluster of the map 14, bomb posed at (684, 696), K = 5 (status 3 forced at the end of the tick 5, the generator set to the seed at that moment), per-frame step on."""
import sys, os
import r2_grass as GR
from r2lib import *
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
BOMB = (684, 696)
summary = []

def go(name, hero, seed, **kw):
    lines = []
    r = GR.run(hero, BOMB, seed=seed, out=lines.append, **kw)
    open(os.path.join(OUT, name + '.txt'), 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')
    births = [(k, b[1], b[4], b[5], b[6]) for k, b in r['births']]
    summary.append('%-34s hero %-11s seed %08X cuts %s births(k,type,x,y,z) %s hurt %s hp_end %d' % (name, hero, seed, sorted(r['cuts']), births, r['hurt'], r['hp_end']))
    return r

SEEDS = [0x12345679, 0x12345678, 0xDEADBEEF, 0x0BADF00D, 0x27182818]
for s in SEEDS:
    go('g_hero780_seed%08X' % s, (780, 696), s)
for s in SEEDS[:2]:
    go('g_hero756_seed%08X' % s, (756, 696), s)
for s in SEEDS[:2]:
    go('g_hero780_others_seed%08X' % s, (780, 696), s, others=True)
for s in SEEDS[:2]:
    go('g_hero756_others_seed%08X' % s, (756, 696), s, others=True)
go('g_hero780_nopf_seed12345679', (780, 696), 0x12345679, pf=False)
# hero hurt scan east of the bomb, same row (tile row 43), seed 12345678
for dx in (24, 30, 36, 40, 44, 48, 54, 60, 66, 72):
    r = GR.run((684 + dx, 696), BOMB, seed=0x12345678, out=lambda l: None)
    summary.append('hurtscan_east dx=%d hero (%d, 696) hurt %s hp_end %d' % (dx, 684 + dx, r['hurt'], r['hp_end']))
open(os.path.join(OUT, 'SUMMARY.txt'), 'w', encoding='utf-8', newline='\n').write('\n'.join(summary) + '\n')
print('done', OUT, len(summary))
