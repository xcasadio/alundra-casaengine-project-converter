"""make_cells.py - E20.h4f2 T1: [slot, status, type, +0x290 as a signed word] for the cells 1..count+2 of every vector of the water-2 pilot file (vec_water2_driver_80035790.json).
The file carries its own `slot_status` (the status poked in each cell 1..63, string keys); the type (+0x68) and the duration (+0x290) of a cell are the words the vector READ (the sweep and the cancellation read a cell's type, and its duration for a type 19, and
nothing else of it), 0 when the code did not read them (a cell the binary never reached: the DLL does not reach it either, and a neutral 0 is a type that is no orb).
Cross-check: every status word (+0x10) the vector READ equals its slot_status, every type and duration read is kept; prints the counts. No instrumented run of vec_water2.py is needed (T1 of h4f2, a deviation from the lesson 1 of h4f1 noted in t1/results.md).
usage: python -I make_cells.py VECTORS OUT"""
import json
import sys

vectors = json.load(open(sys.argv[1]))['vectors']
base, stride = 0x80127D30, 0x294
out = {}
checked = bad = missing = 0
for v in vectors:
    ss = v.get('slot_status')
    if ss is None:
        missing += 1
        continue
    count = v['case']['count']
    reads = {}
    for address, size, value in v['reads']:
        if base <= address < base + 64 * stride:
            slot, offset = divmod(address - base, stride)
            if slot >= 1 and offset in (0x10, 0x68, 0x290):
                reads[(slot, offset)] = value
    for (slot, offset), value in reads.items():
        if offset == 0x10:
            checked += 1
            if ss[str(slot)] != value:
                bad += 1
                print('MISMATCH vector', v['id'], 'slot', slot, 'status read', value, 'slot_status', ss[str(slot)])
    cells = []
    for slot in range(1, min(63, max(count, 0) + 2) + 1):
        w = reads.get((slot, 0x290), 0)
        w = w - (1 << 32) if w >= (1 << 31) else w
        cells.append([slot, ss[str(slot)], reads.get((slot, 0x68), 0), w])
    out[str(v['id'])] = cells
print('vectors', len(vectors), 'without slot_status', missing, 'status reads checked', checked, 'mismatches', bad)
json.dump(out, open(sys.argv[2], 'w'), separators=(',', ':'))
