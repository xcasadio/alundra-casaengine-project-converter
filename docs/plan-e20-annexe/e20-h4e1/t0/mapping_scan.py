"""mapping_scan.py - E20.h4e1 T0 (b): the distinct (address class, size) pairs read and written by the 800 vectors of the wind-1 driver 0x80035EB0 (disc/vec/vec_wind1_80035EB0.json), each with the number of vectors that read / write it, and the member of the DLL
it maps to (the table of disc/report.md 3.2, with the line "+0x144 -> IsOnGround" replaced by the rule of the host of D-H4E1-5). A pair without a member stops T0 (plan).
usage: python -I mapping_scan.py VEC_JSON"""
import json
import sys
from collections import Counter

HERO = 0x80127D30
STR = 0x294
FICHE0 = 0x80190000

# entity offset -> (access, member); the entity words of the slot table
ENT = {
    (0x00, 4): 'identity word (the slot index, written by the map-load init): the adapter rules (pointer <-> Slot)',
    (0x48, 4): 'identity word (+0x48 = -1 by the init): the adapter rules (a dead reference)',
    (0x10, 4): 'Status', (0x20, 4): 'BlockedByEntity', (0x6C, 4): 'Flags',
    (0xB4, 4): 'HitAnimByte (the word read, its low byte is the animation byte, as the adapter of h4b1)', (0x1CC, 4): 'DamagedTickCounter', (0x1D0, 4): 'FrameCollisionTickCounter',
    (0x114, 4): 'PosX', (0x118, 4): 'PosY', (0x11C, 4): 'PosZ',
    (0x1C4, 4): 'BalanceRecord (non-null record or null)',
    (0x88, 4): 'hero TargetAnimationId', (0x18C, 4): 'hero Slope_18c',
    (0x144, 4): 'RULE OF THE HOST (D-H4E1-5): the host gives the newborn a position and a floor such that PosZ <= FloorHeight equals this word; IsOnGround is NOT read',
    (0xB8, 4): 'ForceZ of the newborn',
}
GLOBALS = {
    0x8012712C: 'new field "Hero only": the slot of the last target (D-H4E1-2)',
    0x8012715C: 'ItemUseCounter', 0x80127160: 'ItemUsePhase', 0x80127164: 'ItemInUse',
    0x80134360: 'the parameter count (TargetQuery.StoredCount, D-H4E1-4)', 0x80098708: 'GameRandom.RandomSeed',
    0x800CC058: 'output array of the query (pointers): not modelled', 0x800CC158: 'output array of the query (keys): not modelled (DistanceKey)',
}


def klass(a, size, seen_entities):
    if HERO <= a < HERO + 64 * STR:
        i, o = divmod(a - HERO, STR)
        return ('ent', o, size)
    if a in GLOBALS:
        return ('glob', a, size)
    if 0x800233EC <= a < 0x800233EC + 0x60:
        return ('jt', 0x800233EC, size)
    if 0x800235E0 <= a < 0x800235E0 + 18:
        return ('table', 0x800235E0, size)
    if FICHE0 <= a < FICHE0 + 0x10000:
        return ('fiche', (a - FICHE0) % 0x20, size)
    if 0x800CC058 <= a < 0x800CC058 + 0x400 or 0x800CC158 <= a < 0x800CC158 + 0x400:
        return ('outarr', a & ~0x3FF, size)
    return ('other', a, size)


def main():
    d = json.load(open(sys.argv[1]))['vectors']
    rd, wr = Counter(), Counter()
    for v in d:
        for r in v['reads']:
            rd[klass(r[0], r[1], None)] += 1
        for w in v['writes']:
            wr[klass(w[0], w[1], None)] += 1
    bad = 0
    for label, cnt in (('READ', rd), ('WRITE', wr)):
        print('== %s: %d distinct classes' % (label, len(cnt)))
        for k in sorted(cnt, key=lambda x: (x[0], x[1], x[2])):
            kind, a, size = k
            if kind == 'ent':
                m = ENT.get((a, size))
                print('  slot+0x%X size %d  x%d  -> %s' % (a, size, cnt[k], m or 'NO MEMBER'))
                bad += m is None
            elif kind == 'glob':
                print('  %s size %d  x%d  -> %s' % (hex(a), size, cnt[k], GLOBALS[a]))
            elif kind == 'jt':
                print('  jump-table word 0x%X.. size %d  x%d  -> words of the executable jump table of the cancel dispatcher (rule: the executable tables are not mapped); PlayerManager.CancelItemMode' % (a, size, cnt[k]))
            elif kind == 'table':
                print('  table 0x800235E0.. size %d  x%d  -> WindTome1Ai.Table (the executable\'s table, not mapped to an entity word)' % (size, cnt[k]))
            elif kind == 'fiche':
                print('  balance sheet byte at fiche+0x%X size %d  x%d  -> BalanceRecord.ByteAt (2 + type 11 = 13)' % (a, size, cnt[k]) if a == 13 else '  balance sheet +0x%X size %d  x%d  -> NO MEMBER' % (a, size, cnt[k]))
                bad += a != 13
            elif kind == 'outarr':
                print('  query output array %s size %d  x%d  -> not modelled' % (hex(a), size, cnt[k]))
            else:
                print('  %s size %d  x%d  -> NO MEMBER (outside the slot table / globals)' % (hex(a), size, cnt[k]))
                bad += 1
    print('\nclasses without a member: %d' % bad)
    return bad


if __name__ == '__main__':
    sys.exit(1 if main() else 0)
