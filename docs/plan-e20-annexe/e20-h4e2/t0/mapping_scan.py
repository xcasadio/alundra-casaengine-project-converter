"""mapping_scan.py - E20.h4e2 T0 (b): the distinct (address class, size) pairs read and written by the vectors of the wind-2 driver 0x80036218 (2 000), of the cancellation 0x80034EC4 (500) and of C65 0x8007AF20 (3 440), each with the number of vectors that read / write it, and the member of the DLL it maps to (disc/report.md section 3, completed by the rules of the plan T0 (b)). A pair without a member stops T0 (plan).
usage: python -I mapping_scan.py VECDIR"""
import json
import os
import sys
from collections import Counter

HERO = 0x80127D30
STR = 0x294
FICHE0 = 0x80190000

ENT = {
    (0x04, 4): 'RULE (identity word, the global birth counter): a pointer <-> its Slot; an identity read different from the one stored = a DEAD REFERENCE (proxy Destroyed, Slot -1, D-H4D2-4); no member',
    (0x10, 4): 'Status (Destroyed 0, Loaded 1, Normal 2, Deactivated 3, FlagToDestroy 4)',
    (0x20, 4): 'BlockedByEntity (non-zero word = some entity; written 0 = null)',
    (0x28, 4): 'RULE: the carrier (PlatformEntity); the vectors poke 0',
    (0x68, 4): 'SpriteType (24 = the tornado, other values = other types)',
    (0x6C, 4): 'Flags',
    (0xB4, 4): 'HitAnimByte (the word read, its low byte is the animation byte, as the adapter of h4b1)',
    (0xCC, 4): 'PreviousAdjustedForceX (read by the query-side machine, written by C65)',
    (0xD0, 4): 'PreviousAdjustedForceY (written by C65)',
    (0x114, 4): 'PosX', (0x118, 4): 'PosY', (0x11C, 4): 'PosZ (the DLL value + 1 = the binary word, ADR-0026)',
    (0x1B8, 4): 'RULE: the attached active effect (poked 0 by the vectors)',
    (0x1C4, 4): 'BalanceRecord (non-null record or null)',
    (0x1C8, 4): 'CurrentAttack (its Attribute byte, [+0x1C8] octet 0, & 0xF)',
    (0x1CC, 4): 'DamagedTickCounter', (0x1D0, 4): 'FrameCollisionTickCounter',
    (0x88, 4): 'hero TargetAnimationId', (0x18C, 4): 'hero Slope_18c',
}
GLOBALS = {
    0x80127130: 'ItemSpawnedEntity (the tornado pointer)',
    0x80127134: 'RULE: the identity kept; no member (Status == Destroyed || Slot < 0 on ItemSpawnedEntity = changed, D-H4E2-7)',
    0x8012715C: 'ItemUseCounter', 0x80127160: 'ItemUsePhase', 0x80127164: 'ItemInUse',
    0x80134360: 'the parameter count (TargetQuery.StoredCount, D-H4E2-8; a parameter of the overloads)', 0x80098708: 'GameRandom.RandomSeed',
}


def klass(a, size):
    if HERO <= a < HERO + 64 * STR:
        i, o = divmod(a - HERO, STR)
        return ('ent', o, size)
    if a in GLOBALS:
        return ('glob', a, size)
    if 0x800233EC <= a < 0x800233EC + 0x60:
        return ('jt', 0x800233EC, size)
    if 0x80022488 <= a < 0x80022888:
        return ('dirtab', 0x80022488, size)
    if 0x800CC058 <= a < 0x800CC058 + 0x400 or 0x800CC158 <= a < 0x800CC158 + 0x400:
        return ('outarr', a & ~0x3FF, size)
    if FICHE0 <= a < FICHE0 + 0x10000:
        return ('fiche', (a - FICHE0) % 0x20, size)
    if 0x800204F0 <= a < 0x800204F0 + 0x200 and size == 2:
        return ('sin', 0x800204F0, size)
    if 0x800206F0 <= a < 0x800206F0 + 0x200 and size == 2:
        return ('cos', 0x800206F0, size)
    if 0x80023654 <= a < 0x80023654 + 0x40 and size == 2:
        return ('tabx', 0x80023654, size)
    if 0x80023694 <= a < 0x80023694 + 0x40 and size == 2:
        return ('taby', 0x80023694, size)
    if 0x801E7000 <= a < 0x801E7000 + 0x200 and size == 1:
        return ('bal', 0x801E7000, size)
    if a == 0x801E7800 and size == 1:
        return ('bal2', a, size)
    if a in (0x801E8054, 0x801E8058, 0x801E805C) and size == 4:
        return ('fx', a, size)
    if a == 0 and size == 1:
        return ('zero', 0, size)
    return ('other', a, size)


def main():
    rd, wr = Counter(), Counter()
    n = 0
    for f in ('vec_wind2_driver_80036218', 'vec_cancel_wind2_80034EC4', 'vec_c65_8007AF20'):
        d = json.load(open(os.path.join(sys.argv[1], f + '.json')))['vectors']
        n += len(d)
        for v in d:
            for r in set((x[0], x[1]) for x in v['reads']):
                rd[klass(r[0], r[1])] += 1
            for w in set((x[0], x[1]) for x in v['writes']):
                wr[klass(w[0], w[1])] += 1
    print('vectors scanned', n)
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
                print('  jump-table word 0x%X.. size %d  x%d  -> executable jump table of the cancel dispatcher (not mapped, rule of h4d2 6); PlayerManager.CancelItemMode' % (a, size, cnt[k]))
            elif kind == 'dirtab':
                print('  direction tables 0x%X.. size %d  x%d  -> state of the image read by GetDirectionToTarget (not mapped); ScriptHelper.GetDirectionToTarget, P13/P13b' % (a, size, cnt[k]))
            elif kind == 'fiche':
                print('  balance sheet byte at fiche+0x%X size %d  x%d  -> BalanceRecord.ByteAt (2 + type 11 = 13)' % (a, size, cnt[k]) if a == 13 else '  balance sheet +0x%X size %d  x%d  -> NO MEMBER' % (a, size, cnt[k]))
                bad += a != 13
            elif kind in ('sin', 'cos', 'tabx', 'taby', 'bal', 'bal2', 'fx', 'zero'):
                print('  %s: %d distinct addresses-class x%d reads/writes  -> %s' % (kind, 1, cnt[k], {
                    'sin': 'the table sin256 of the executable 0x800204F0 (256 s16): read only through the tables class of D-H4E2-2 (compared mot a mot by (t1)); C65 reads 32 entries',
                    'cos': 'the table cos256 of the executable 0x800206F0 (256 s16): same as sin',
                    'tabx': 'AnimationTables.OffsetXList (0x80023654, 32 s16, equal word for word, plan fact)',
                    'taby': 'AnimationTables.OffsetYList (0x80023694)',
                    'bal': 'balance sheet bytes of the executable image (0x801E70xx): BalanceRecord.ByteAt (the byte 2 + type), state of the image, not mapped to an entity word',
                    'bal2': 'byte 0x801E7800 of the image: read by the hit pass side of the machine (state of the image, rule 6 of h4d2), not mapped',
                    'fx': 'EffectSlot ForceX / ForceY / ForceZ (+0x54 / +0x58 / +0x5C of the effect created by the stub, base 0x801E8000+0x54...)',
                    'zero': 'RULE: the byte read at the address 0 by the 108 noattack vectors of C65 (no [+0x1C8]): no oracle, those vectors are skipped (plan T0 (b))'}[kind]))
            elif kind == 'outarr':
                print('  query output array %s size %d  x%d  -> not modelled (TargetQuery.Find returns the list)' % (hex(a), size, cnt[k]))
            else:
                print('  %s size %d  x%d  -> NO MEMBER (outside the slot table / globals)' % (hex(a), size, cnt[k]))
                bad += 1
    print('\nclasses without a member: %d' % bad)
    return bad


if __name__ == '__main__':
    sys.exit(1 if main() else 0)
