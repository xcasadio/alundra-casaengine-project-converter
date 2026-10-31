"""Critic: do the map event programs of the 15 maps with a magic pot address a pot by its record id (a search type below 0x80 is a raw entity-record id)? Reads every opcode of every program of each map
(Codes walked with the repo's opcode size table) and lists the ones whose operand byte 1 (or 2) equals the record id of a pot, for the opcodes the runner passes to GetMatchingEntitiesBySearchType."""
import sys
sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, 'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-feedback/h3c-beans/tools/corpus')
import m
POT = [12, 14, 15, 17, 60, 77, 139, 144, 145, 342, 356, 380, 407, 431, 439, 447]
print('opcodes with "entity" in their name:', {hex(k): v for k, v in m.NM.items() if 'ntity' in v})
SEARCH_OPS = set(k for k, v in m.NM.items() if 'ntity' in v) | {0x59, 0x5D, 0x9F, 0x2C, 0x43, 0xB8, 0x8D, 0xA9, 0xAA, 0x86, 0x87, 0xA1, 0xA3, 0x42, 0x64, 0x65, 0x2E, 0x8B, 0x1A}
total = 0
for mid in POT:
    mp = m.Map(mid)
    pots = [int(r['Index']) for r in mp.records if 'Pot magique' in r.get('EntityName', '')]
    C = mp.C
    pc = 0
    refs = []
    while pc < len(C):
        op = C[pc]
        sz = m.SZ.get(op) or 1
        b = C[pc:pc + sz]
        if op in SEARCH_OPS and len(b) > 1:
            for k in (1, 2):
                if k < len(b) and b[k] in pots and b[k] < 0x80:
                    refs.append((pc, hex(op), m.NM.get(op, '?'), list(b)))
        pc += sz
    total += len(refs)
    print('map %3d pots(record ids) %s  possible refs: %d' % (mid, pots, len(refs)))
    for r in refs[:12]:
        print('     ', r)
print('total', total)
