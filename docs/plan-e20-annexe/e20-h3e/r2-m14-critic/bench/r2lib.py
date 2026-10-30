"""r2lib.py - h3e round 2, map 14: shared helpers (own code; infra = the copied oracle bench: Machine, World, spellworld.make, h3_game).

The REAL cell field of the map 14 (data-extracted/data/map_14.json: height byte, slope, walkability, ground property) is written into the oracle's tile table by G.make(cells=...).
Everything the harness writes is listed by the callers (positions of the entities, the status 3 of a bomb, a seed); nothing else is written.
Pixels: x, y in pixels (integers), z in pixels (cell height byte * 16, raw = px << 16).
"""
import sys
import os
import json
import h3_game as G
from h3_game import *
import scen_zone335 as Z
import world as W
from machine import s32, M32
from my_maps import DATA

RNG = 0x80098708
LOOT = (99, 100, 101, 102, 111, 114, 115, 116)
H0 = W.ent(0)

_cache = {}


def mapcells(mapid):
    if isinstance(mapid, str) and mapid.startswith('flat'):
        zb = int(mapid[4:] or 0)              # 'flat' = all cells height byte 0, 'flat3' = all cells height byte 3, walkability 0, ground property 0

        def flat(col, row):
            return (zb, 0, 0, 0)
        return flat, {}
    if mapid not in _cache:
        d = json.load(open(DATA + 'map_%d.json' % mapid, encoding='utf-8-sig'))
        by = {(t['TileX'], t['TileY']): t for t in d['Map']['MapTiles'] if t}
        _cache[mapid] = by

    by = _cache[mapid]

    def cells(col, row):
        t = by.get((col, row))
        if not t:
            return (0, 0, 0, 0)
        return (t['Height'], t['Slope'], t['Walkability'], t['GroundProperty'])
    return cells, by


def zpx(cells, x, y):
    """the height of the cell under the pixel, in pixels"""
    return cells(x // 24, y // 16)[0] * 16


def step(s):
    return (s * 0x7D2B89DD + 0xE06A02E7) & M32


def draws(a, b, lim=60):
    s = a
    for n in range(lim):
        if s == b:
            return n
        s = step(s)
    return -1


def snd_fx(m, j0):
    js = [j for j in m.journal[j0:] if not j[1].startswith('pass_')]
    snd = [x[2] for x in js if x[1] == 'sound' and x[2] != 0]
    fx = [(x[2][1], round(s32(x[2][3]) / 65536, 2), round(s32(x[2][4]) / 65536, 2), round(s32(x[2][5]) / 65536, 2)) for x in js if x[1] == 'effect_3BDD8']
    fx2 = [(x[2][1], round(s32(x[2][3]) / 65536, 2), round(s32(x[2][4]) / 65536, 2), round(s32(x[2][5]) / 65536, 2)) for x in js if x[1] == 'effect_3BE74']
    return snd, fx, fx2


def live_slots(m):
    return {i for i in range(1, 64) if m.peeks(W.ent(i) + 0x10) or m.peek(W.ent(i) + 0x68)}


def describe(m, e):
    return '(type %d, st %d, kind +0x274=%d, pos (%.2f, %.2f, %.2f))' % (m.peeks(e + 0x68), m.peeks(e + 0x10), m.peeks(e + 0x274), m.peeks(e + 0x114) / 65536, m.peeks(e + 0x118) / 65536, m.peeks(e + 0x11C) / 65536)


def make_world(mapid, hero, hero_dir='down', hero_hp=10, indices=(1, 2) + LOOT, seed=0x12345678, hero_hold_dir=None):
    """a world with the real cells of the map `mapid`, the hero at the pixel `hero` standing on its cell (z = cell height byte << 20, +1 raw like the critic's k_rock_throw)"""
    cells, by = mapcells(mapid)
    m, STATS = G.make(None, hero_px=hero, cells=cells, hero_dir=G.DIRS[hero_dir], indices=indices, seed=seed, hp=hero_hp)
    m.poke(HERO + 0x11C, (cells(hero[0] // 24, hero[1] // 16)[0] << 20) + 1)
    return m, cells


def spawn_page(m, page, idx, x, y, zpix, d=0):
    """the real SpawnWarpEntity 0x80039F58 (page 0 = global, 1 = map page) at the pixel (x, y), z in pixels"""
    sp = 0x801FFF00
    m.poke(sp + 0x10, int(y * 65536) & M32)
    m.poke(sp + 0x14, int(zpix * 65536) & M32)
    m.poke(sp + 0x18, d)
    return m.call(0x80039F58, H0, page, idx, int(x * 65536) & M32) & M32


# ---------------------------------------------------------------------------------------------------------------------------------
# the real placements of the map 14 (data-extracted/data/map_14.json SpriteInfo.Entities), spawned by the real SpawnWarpEntity
# page rule (reading of scen_zone335): the sprite table index of a placement is a MAP-page record when the map has a SpriteRecord of that Sector5Id (79, 136, 144, 153, 199), else a GLOBAL sprite.
# The map event programs (A/B/C/D/E/F bytecode) are NOT run by the oracle (no event interpreter in the bench): only the native programs of the sprite headers run.
# ---------------------------------------------------------------------------------------------------------------------------------
import bank as _bank
MAP_RECORD_IDX = (79, 136, 144, 153, 199)
_REC_BASE = 0x801C8000
_PTAB2 = 0x801EA800
_MAPPAGE = 0x80126E70


def install_map_records(m, idxs=MAP_RECORD_IDX, mapid=14):
    d = json.load(open(DATA + 'map_%d.json' % mapid, encoding='utf-8-sig'))
    recs = d['SpriteInfo']['SpriteRecords']
    m.zero(_PTAB2, 256 * 4)
    ends = {}
    for n, i in enumerate(idxs):
        addr = _REC_BASE + n * 0x2000
        info = _bank.install(m, addr, addr, recs[i])
        assert info['end'] < addr + 0x2000, (i, hex(info['end']))
        m.poke(_PTAB2 + 4 * i, addr)
        ends[i] = info['end']
    m.poke(_MAPPAGE + 0xC, _PTAB2)
    m.poke(_MAPPAGE + 0x10, 256)
    return ends


def placements(mapid=14):
    d = json.load(open(DATA + 'map_%d.json' % mapid, encoding='utf-8-sig'))
    out = []
    for i, e in enumerate(d['SpriteInfo']['Entities']['Entities']):
        if e is None:
            continue
        out.append(dict(rec=i, idx=e['SpriteTableIndex'], x=e['XPos'] * 12 + 12, y=e['YPos'] * 8 + 8, h8=e['Height'], dirn=e['SpriteDirection'], C=e['EventCodesC_TickIndex'], A=e['EventCodesA_LoadIndex'], D=e['EventCodesD_TouchIndex']))
    return out


def spawn_placements(m, recs, skip=(), mapid=14):
    """spawn the listed placement records (indices) at their pixel, z = Height * 8 px, direction = SpriteDirection >> 3 (a harness choice: the map loader's exact rule is not run); returns {rec: entity address}"""
    ps = {p['rec']: p for p in placements(mapid)}
    ent = {}
    for r in recs:
        if r in skip or r not in ps:
            continue
        p = ps[r]
        page = 1 if p['idx'] in MAP_RECORD_IDX else 0
        e = spawn_page(m, page, p['idx'], p['x'], p['y'], p['h8'] * 8, p['dirn'] >> 3)
        ent[r] = e
    return ent
