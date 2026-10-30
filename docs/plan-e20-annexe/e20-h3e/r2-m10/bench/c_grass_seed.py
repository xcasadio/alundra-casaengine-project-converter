"""k_grass_real.py (a copy of k_grass_loot.py whose cell field is the REAL one of the map 14 (data-extracted/data/map_14.json), the bomb born posed at the centre of the bush cluster of the columns 26-29, rows 40-44, 17 bushes of the 25 cells, next to the cell (31, 43) of the presets bombe-m14 and herbe-m14).

k_grass_loot.py - h3e reading, arc 3: the grass cut by a bomb WITH its loot (the loot objects are installed: the global sprites 99-102, 111, 114-116 = the items 0x45-0x48, 0x51, 0x54-0x56) and with the optional FULL TABLE.
A copy of sc_grass_placed_pf.py (E20.h3a T0 (c), the same 25 bush cells columns 8-12 rows 10-14, the bomb born posed at (252, 200), put to status 3 by the harness at the end of the tick K = 5, the generator at the seed
0x12345678 at that tick, the per-frame step of the binary added AFTER rng1 of every tick), with three additions: the loot objects can be born, every entity born is listed (tick, type = item + 0x1E, kind +0x274, position),
and, with the argument 'full', the 64-slot table is filled with static blocks (global sprite 25) BEFORE the status 3, so the loot births fail (the draws are still made).
usage: python -B k_grass_loot.py [full] [BX BY]"""
import sys
import h3_game as G
from h3_game import *

LOOT = (99, 100, 101, 102, 111, 114, 115, 116)
FULL = 'full' in sys.argv
nums = [a for a in sys.argv[1:] if a != 'full']
BX = int(nums[0]) if len(nums) > 0 else 28 * 24 + 12
BY = int(nums[1]) if len(nums) > 1 else 43 * 16 + 8
K, N = 5, 80
SEED = int(__import__('os').environ.get('SEEDV','0x12345678'),0)
RNG = 0x80098708
M32 = 0xFFFFFFFF


def step(s):
    return (s * 0x7D2B89DD + 0xE06A02E7) & M32


def draws(a, b):
    s = a
    for n in range(0, 60):
        if s == b:
            return n
        s = step(s)
    return -1


import json, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'h3critic', 'run'))
from my_maps import DATA
_d = json.load(open(DATA + 'map_14.json', encoding='utf-8-sig'))
_by = {(t['TileX'], t['TileY']): t for t in _d['Map']['MapTiles'] if t}


def cells(col, row):
    t = _by.get((col, row))
    return (t['Height'], t['Slope'], t['Walkability'], t['GroundProperty']) if t else (0, 0, 0, 0)


m, STATS = G.make(None, hero_px=(100, 100), cells=cells, indices=(1, 2, 25) + LOOT)
m.poke(HERO + 0x11C, (cells(100 // 24, 100 // 16)[0] << 20) + 1)
H = G.HERO
b = G.spawn_global(m, 2, BX, BY)
assert b
m.poke(b + 0x274, 240)
filled = 0
if FULL:
    # the table is filled with static blocks, far from the scene; the bomb keeps its slot
    for k in range(120):
        p = G.spawn_global(m, 25, 600 + (k % 20) * 24, 700 + (k // 20) * 16)
        if not p:
            break
        filled += 1


def cellword(c, r):
    return m.peek(W.TILES + 0x604 + r * W.ROW + c * 8) & 0xFFFF


GRID = [(c, r) for c in range(24, 33) for r in range(38, 48) if _by[(c, r)]['Walkability'] & 2]
state = {c: cellword(*c) for c in GRID}
used0 = {i for i in range(1, 64) if m.peeks(W.ent(i) + 0x10) or m.peek(W.ent(i) + 0x68)}
print('bomb born at (%d, %d), slot %#x ; table %s (%d blocks added, %d slots in use besides the hero) ; bush cells of the real map 14 in columns 24-32, rows 38-47: %d ; K = %d ; seed %#x' % (
    BX, BY, b, 'FULL' if FULL else 'free', filled, len(used0), len(GRID), K, SEED))
pad = W.Pad()
cut_all = []
known = set(used0)
births = []
for t in range(1, K + N + 1):
    m.tick_no = t
    j0 = len(m.journal)
    rng0 = m.peek(RNG)
    W.tick(m, pad, 0, check_pad=False)
    rng1 = m.peek(RNG)
    js = [j for j in m.journal[j0:] if not j[1].startswith('pass_')]
    if t == K:
        m.poke(b + 0x10, 3)
        m.poke(RNG, SEED)
        known = {i for i in range(1, 64) if m.peeks(W.ent(i) + 0x10) or m.peek(W.ent(i) + 0x68)}
        continue
    if t < K:
        continue
    now = {c: cellword(*c) for c in GRID}
    cut = sorted(c for c in GRID if now[c] != state[c])
    state = now
    cut_all += [(t - K, c) for c in cut]
    fx = [(x[2][1], round(s32(x[2][3]) / 65536, 1), round(s32(x[2][4]) / 65536, 1), round(s32(x[2][5]) / 65536, 1)) for x in js if x[1] == 'effect_3BDD8']
    snd = [x[2] for x in js if x[1] == 'sound' and x[2] != 0]
    new = []
    for i in range(1, 64):
        e = W.ent(i)
        if (m.peeks(e + 0x10) or m.peek(e + 0x68)) and i not in known:
            known.add(i)
            new.append((i, m.peeks(e + 0x68), m.peeks(e + 0x274), round(m.peeks(e + 0x114) / 65536, 1), round(m.peeks(e + 0x118) / 65536, 1), round(m.peeks(e + 0x11C) / 65536, 1)))
            births.append((t - K, new[-1]))
    bs = (m.peeks(b + 0x10), m.peeks(b + 0x88), 1 if m.peek(b + 0x1D4) else 0)
    if cut or fx or snd or new or rng0 != rng1 or t - K in (1, 17, 32, 53, 54):
        line = 'k%+4d rng0=%08X rng1=%08X draws=%d bomb(st,tanim,box)=%s' % (t - K, rng0, rng1, draws(rng0, rng1), bs)
        if cut: line += ' cut=%s' % cut
        if fx: line += ' fx=%s' % fx
        if snd: line += ' snd=%s' % snd
        if new: line += ' NEW(slot,type,kind274,x,y,z)=%s' % new
        print(line)
    m.poke(RNG, step(rng1))
    if bs[0] == 0 and t - K > 56:
        break
print('cells cut, sorted (col,row):', sorted(c for _, c in cut_all), 'count', len(cut_all))
print('entities born after the status 3 (k, (slot,type,kind,x,y,z)):', births)
print('hero hp', m.peeks(H + 0x14))
