"""m10lib.py - h3e-r2-m10: the INTEGRATED oracle of the map 10 (secret rock, bomb, child, gift).

What is REAL (code of ALUN_CD.EXE, France, run by the MIPS machine):
  - MovePlayer 0x80031B50 (the pad), the bomb C62 (native programs of the sprite 2), the entity passes 0x80038634 / 0x800386D0 / 0x80038998 / 0x800384F4 / 0x80038E18 / 0x80038364 / 0x80039300;
  - the event-program RUNNER 0x8004205C on the rock block (record 104 of the map 10, program C[75] = byte 203 of its record), with its REAL program start 0x80041EE4 (the tables of the map page);
  - the REAL handlers of the program (0x2B, 0x62, 0x95, 0x4B, 0x8E, 0x37, 0x8F, 0x8B, Break, 0x5B, 0x5E, 0x8D, 0x59, End);
  - the REAL spawn of a map record 0x8003A1B8 (the block at the load, the child by the opcode 0x8B: owner = the block, ParentEntity = +0x0C);
  - the REAL map-event machine 0x8003C510 (init) / 0x8003C67C (the pass of the frame, BEFORE the tick passes in 0x8002E0xx) on the 22 B programs of the map (B[8] = the gift) with the REAL flag tests and the REAL 0x82.
What the HARNESS writes (nothing else): the cell field of the map (as k_rock_throw.py), the pad, the map page 0x80126E70 (the record table, the code bytes, the program tables A..F and the map events, all copied
byte for byte from data-extracted/data/map_10.json), the flags words, the hero position / z, the scratch zeros of the BSS words the real code reads.
"""
import sys
import os
import json
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'h3critic', 'run'))
import h3_game as G
from h3_game import *
from my_maps import DATA
import lib
import bank

MAPPAGE = 0x80126E70
REC_ADDR = 0x801D8000
CODE_ADDR = 0x801D9000
TAB_ADDR = 0x801DB000
EVT_ADDR = 0x801DC000
FLAGS0 = 0x801EB344            # flag bank selected by bit 15 clear (handler 0x8003DDDC / 0x8003DE6C)
FLAGS1 = 0x801EBA40
RUNNER = 0x8004205C
SPAWN_REC = 0x8003A1B8
EVT_INIT = 0x8003C510
EVT_PASS = 0x8003C67C

LETTERS = 'ABCDEF'


class MapData:
    def __init__(self, mapid):
        self.mapid = mapid
        self.d = json.load(open(DATA + 'map_%d.json' % mapid, encoding='utf-8-sig'))
        by = {(t['TileX'], t['TileY']): t for t in self.d['Map']['MapTiles'] if t}
        self.by = by
        si = self.d['SpriteInfo']
        self.entities = si['Entities']['Entities']
        ec = si['EventCodes']
        self.codes = ec['Codes']
        self.tables = [ec['EventCodes%sTable' % L] for L in LETTERS]
        self.events = si['MapEvents']['Records']

    def cells(self, col, row):
        t = self.by.get((col, row))
        if not t:
            return (0, 0, 0, 0)
        return (t['Height'], t['Slope'], t['Walkability'], t['GroundProperty'])


def s8(v):
    return v & 0xFF


def install_map_page(m, md, with_events=True, event_filter=None):
    """write the map page 0x80126E70 and its data from the JSON of the map.  Layout read in the binary:
       +0x08 record table (20 bytes per record), +0x14 record count, +0x28 map-event table (8 bytes per event), +0x30 code base, +0x34 + 4 * letter: u16 offset table of the letter."""
    m.zero(MAPPAGE, 0x50)
    # records: 4 window bytes, enabled, direction/flags, sprite index, XPos, YPos, Height, A..F program indexes, u16 _10, u16 Contents
    m.zero(REC_ADDR, 128 * 20)
    for i, e in enumerate(md.entities):
        if not e:
            continue
        b = [e['XMin'], e['YMin'], e['XMax'], e['YMax'], e['IsEnabled'], e['SpriteDirection'], e['SpriteTableIndex'], e['XPos'], e['YPos'], e['Height'],
             e['EventCodesA_LoadIndex'], e['EventCodesB_MapIndex'], e['EventCodesC_TickIndex'], e['EventCodesD_TouchIndex'], e['EventCodesE_DeactivateIndex'], e['EventCodesF_InteractIndex']]
        b = [x & 0xFF for x in b] + [e['_10'] & 0xFF, (e['_10'] >> 8) & 0xFF, e['Contents'] & 0xFF, (e['Contents'] >> 8) & 0xFF]
        m.poke_bytes(REC_ADDR + 20 * i, bytes(b))
    m.poke(MAPPAGE + 0x08, REC_ADDR)
    m.poke(MAPPAGE + 0x14, 128)
    # code bytes
    m.poke_bytes(CODE_ADDR, bytes(md.codes))
    m.poke(MAPPAGE + 0x30, CODE_ADDR)
    addr = TAB_ADDR
    for k, tab in enumerate(md.tables):
        m.poke(MAPPAGE + 0x34 + 4 * k, addr)
        for j, off in enumerate(tab):
            m.poke16(addr + 2 * j, off)
        addr += 2 * max(len(tab), 1)
        addr = (addr + 3) & ~3
    assert addr < EVT_ADDR
    # map events: 8 bytes each (X1, Y1, X2, Y2, B index, 3 unknown bytes), terminated by a zero first word
    m.zero(EVT_ADDR, 8 * 130)
    if with_events:
        for i, e in enumerate(md.events):
            if not e:
                continue
            if event_filter is not None and not event_filter(i, e):
                continue
            m.poke_bytes(EVT_ADDR + 8 * i, bytes([e['X1'], e['Y1'], e['X2'], e['Y2'], e['EventCodesBIndex'], e['Ub1'], e['Ub2'], e['Ub3']]))
    m.poke(MAPPAGE + 0x28, EVT_ADDR)


MAPSPR_PTAB = 0x801DD000
# free RAM of the oracle (no reference to it in the code of the binary, scan_addrs.py): the gaps of 0x801A0000..0x801E7FFF between the synthetic structures (hero record, global sprites, map header, cells, stats, ...)
MAPSPR_GAPS = [(0x801C3000, 0x801D0000), (0x801DE000, 0x801E1000), (0x801E2000, 0x801E8000)]


def bank_size(rec):
    R = bank.build_regions(rec)
    pos = 0x20 + len(R['animsets'])
    pos = (pos + 0xF) & ~0xF
    pos += len(R['anims']); pos = (pos + 0xF) & ~0xF
    pos += len(R['coll']); pos = (pos + 0xF) & ~0xF
    pos += len(R['imgs']); pos = (pos + 0xF) & ~0xF
    return pos


def install_map_sprites(m, md):
    """the sprite records of the map itself (SpriteInfo.SpriteRecords, 22 of the 257 slots), laid out like the global ones (bank.install) in the free gaps of the oracle's RAM, and the map page pointer table (+0x0C,
       count +0x10): the entities of the map records with the bit 0x80 of SpriteDirection (the NPCs: record 34 = sprite 12, record 31 = sprite 30...) are then born by the REAL spawn."""
    m.zero(MAPSPR_PTAB, 257 * 4)
    gaps = [list(g) for g in MAPSPR_GAPS]
    for i, r in enumerate(md.d['SpriteInfo']['SpriteRecords']):
        if not r:
            continue
        sz = bank_size(r)
        for g in gaps:
            if g[0] + sz <= g[1]:
                addr = g[0]
                g[0] = (g[0] + sz + 0xF) & ~0xF
                break
        else:
            raise RuntimeError('no room for the map sprite %d' % i)
        info = bank.install(m, addr, addr, r)
        assert info['end'] - addr == sz, (info['end'] - addr, sz)
        m.poke(MAPSPR_PTAB + 4 * i, addr)
    m.poke(MAPPAGE + 0x0C, MAPSPR_PTAB)
    m.poke(MAPPAGE + 0x10, 257)


def flag_addr(f):
    bank = FLAGS1 if (f & 0x8000) else FLAGS0
    return bank + ((f >> 3) & 0xFFC), f & 31


def init_flags(m, raised=()):
    # bank 0 = 0x801EB344 .. the player stats block at 0x801EB82C (the flags used by the programs are < 8192 -> 0x400 bytes, below the stats); bank 1 = 0x801EBA40 (local flags: 0x80 bytes)
    m.zero(FLAGS0, 0x400)
    m.zero(FLAGS1, 0x80)
    for f in raised:
        a, b = flag_addr(f)
        m.poke(a, m.peek(a) | (1 << b))


# BSS words of the binary that the code reads before anything writes them in this run (PS1 BSS is zero at power on); each was found as a new "uninitialised read" of the shadow, its reader decoded:
BSS_ZERO_M10 = [
    (0x80152F08, 4, 'menu state word: 0x80045004 tests bit 2 (called by the pickup native 0x8007C174 @0x8007C488); 0x8004502C writes 0 when the menu closes, 0x800452A8 writes 5 when it opens: 0 = no menu'),
    (0x801EBB40, 0x100, 'scratch text buffer of the formatter 0x80081EAC / 0x800816D4 / 0x80081FB8 (the pickup message of the gain): empty string; its content does not change any tick'),
    (0x801ECA3C, 4, 'word of the flag bank 1 that SetFlag 0x80032B28 reaches with the id -1 (the pickup stores [+0x280] = -1 for a record with no flag): zero; the write that follows is the binary'),
]


def init_bss_m10(m):
    for a, n, _ in BSS_ZERO_M10:
        m.zero(a, n)


def get_flag(m, f):
    a, b = flag_addr(f)
    return (m.peek(a) >> b) & 1


def hero_tile_fields(m):
    return m.peeks(HERO + 0x120), m.peeks(HERO + 0x124)


def build(md, hx, hy, hdir, indices=(1, 2, 25, 100, 247), item=0x23, flags_raised=(), events=True, event_filter=None, weapon=1, extra_items=(), spawn_block=True, map_sprites=True):
    """the integrated world: the hero at (hx, hy) on the ground of its cell, the map page, the block of the record 104 (spawned by the REAL 0x8003A1B8), the map events (REAL 0x8003C510)."""
    m, STATS = G.make(item, hero_px=(hx, hy), cells=md.cells, hero_dir=G.DIRS[hdir], indices=indices, weapon=weapon, extra_items=extra_items)
    hz = md.cells(hx // 24, hy // 16)[0] << 20
    m.poke(HERO + 0x11C, hz + 1)
    install_map_page(m, md, with_events=events, event_filter=event_filter)
    if map_sprites:
        install_map_sprites(m, md)
    init_flags(m, flags_raised)
    init_bss_m10(m)
    # the template state the event init copies to every event slot (0x8013D888, 0x48 bytes): BSS zero
    # the map-event slot array of the binary (0x8013C688 .. 64 slots of 0x48 bytes, read at 0x8003C5B0 / 0x8003C67C: lui 0x8014 - 0x3978) and the template state it is initialised from (0x8013D888, 0x48 bytes): BSS zero
    m.zero(0x8013C688, 64 * 0x48 + 0x48)
    blk = None
    if spawn_block:
        blk = m.call(SPAWN_REC, 0, 104, 1) & M32
        assert blk, 'the block was not born'
    if events:
        m.call(EVT_INIT)
    m.uninit_reads.clear()
    return m, STATS, blk


def s(m, a):
    return m.peeks(a)


def pos(m, e):
    return (m.peeks(e + 0x114) / 65536.0, m.peeks(e + 0x118) / 65536.0, m.peeks(e + 0x11C) / 65536.0)


def frame(m, pad, hold, t, run_events=True):
    """one FRAME as 0x8002E0xx runs it: the map-event pass 0x8003C67C, then the tick passes 0x8003B388 (the 8 passes of world.tick)"""
    m.tick_no = t
    if run_events:
        m.call(EVT_PASS)
    W.tick(m, pad, hold, check_pad=False)


def find_slots(m):
    out = []
    for i in range(64):
        e = W.ent(i)
        if m.peeks(e + 0x10):
            out.append((i, e, m.peeks(e + 0x68), m.peeks(e + 0x64), m.peeks(e + 0x48)))
    return out
