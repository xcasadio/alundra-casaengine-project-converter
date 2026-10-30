"""drive_final_uninit.py OUT - the grass and rock keys re-run with the 'ordinary play' initialisation (11 bytes written 0 by the harness right after the world is built: 0x80152F08 x4, 0x801ECA3C x4, 0x801EBBCA x2, 0x801EBB40 x1),
printing the number of uninitialised-read sites of the machine after each key (must be 0) and whether the report equals the baseline file of out/grass_A, out/rock_A."""
import sys, os
import r2lib as L
from r2lib import *
import r2_grass as GR
import r2_rock as RK
BASE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'out')
ORD = [0x80152F08 + i for i in range(4)] + [0x801ECA3C + i for i in range(4)] + [0x801EBBCA + i for i in range(2)] + [0x801EBB40]
holder = []
def init0(m):
    holder.append(m)
    for a in ORD:
        m.poke8(a, 0)
res = []
def same(lines, path):
    ref = open(path, encoding='utf-8').read().split('\n')
    ref = [l for l in ref if l != '']
    return ref == lines
for hero, seed, others in (((780, 696), 0x12345679, False), ((780, 696), 0x12345678, False), ((780, 696), 0xDEADBEEF, False), ((780, 696), 0x0BADF00D, False), ((780, 696), 0x27182818, False),
                           ((756, 696), 0x12345679, False), ((756, 696), 0x12345678, False), ((780, 696), 0x12345679, True), ((780, 696), 0x12345678, True), ((756, 696), 0x12345679, True), ((756, 696), 0x12345678, True)):
    lines = []
    GR.run(hero, (684, 696), seed=seed, out=lines.append, post_world=init0, others=others)
    name = 'g_hero%d%s_seed%08X' % (hero[0], '_others' if others else '', seed)
    res.append('%-40s uninit sites %d ; report %s' % (name, len(holder[-1].uninit_reads), 'IDENTICAL to out/grass_A/%s.txt' % name if same(lines, os.path.join(BASE, 'grass_A', name + '.txt')) else 'DIFFERENT from out/grass_A/%s.txt' % name))
for x, walk, hp0, name in ((300, [], 10, 'rock_x300_nowalk'), (304, [], 10, 'rock_x304_nowalk'), (308, [], 10, 'rock_x308_nowalk'), (312, [], 10, 'rock_x312_nowalk'), (316, [], 10, 'rock_x316_nowalk'), (324, [], 10, 'rock_x324_nowalk'),
                           (300, [(320, 326, 'left')], 10, 'rock_x300_walk_K74_K80'), (304, [(320, 326, 'left')], 10, 'rock_x304_walk_K74_K80'), (308, [(320, 326, 'left')], 10, 'rock_x308_walk_K74_K80'), (312, [(320, 326, 'left')], 10, 'rock_x312_walk_K74_K80'),
                           (316, [], 5, 'rock_x316_hp5_nowalk'), (324, [], 5, 'rock_x324_hp5_nowalk')):
    lines = []
    ev = RK.run(x, out=lines.append, post_world=init0, walk=walk, hp0=hp0)
    RK.report(ev, x, out=lines.append)
    res.append('%-40s uninit sites %d ; report %s' % (name, len(holder[-1].uninit_reads), 'IDENTICAL to out/rock_A/%s.txt' % name if same(lines, os.path.join(BASE, 'rock_A', name + '.txt')) else 'DIFFERENT from out/rock_A/%s.txt' % name))
open(sys.argv[1], 'w', encoding='utf-8', newline='\n').write('\n'.join(res) + '\n')
print('\n'.join(res))
