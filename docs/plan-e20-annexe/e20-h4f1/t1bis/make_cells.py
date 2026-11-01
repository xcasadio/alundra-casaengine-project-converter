"""make_cells.py - E20.h4f1 T1 bis: [slot, status, type, +0x290 as a signed word] poked in the cells 1..count+2 by prep_entities for every vector of the pilot, from the dump of the instrumented copy of vec_water1.py (t0/instrument_vec.py),
cross-checked against the words each vector READ (type +0x68, duration +0x290, status +0x10): the dump is the vector's own poke, one entry per vector in the order of the file.
usage: python -I make_cells.py DUMP VECTORS OUT"""
import json
import sys

dump = json.load(open(sys.argv[1]))
vectors = json.load(open(sys.argv[2]))['vectors']
base, stride = 0x80127D30, 0x294
assert len(dump) == len(vectors), (len(dump), len(vectors))
out = {}
checked = bad = 0
for v, cells in zip(vectors, dump):
    count = v['case']['count']
    keep = [c for c in cells if c[0] <= max(count, 0) + 2]
    for address, size, value in v['reads']:
        if address < base or address >= base + 64 * stride:
            continue
        slot, offset = divmod(address - base, stride)
        if slot < 1 or offset not in (0x10, 0x68, 0x290):
            continue
        cell = cells[slot - 1]
        assert cell[0] == slot
        want = {0x10: cell[1], 0x68: cell[2], 0x290: cell[3]}[offset]
        checked += 1
        if want != value:
            bad += 1
            print('MISMATCH vector', v['id'], 'slot', slot, hex(offset), 'dump', want, 'read', value)
    out[str(v['id'])] = [[c[0], c[1], c[2], c[3] - (1 << 32) if c[3] >= (1 << 31) else c[3]] for c in keep]
print('vectors', len(vectors), 'reads checked', checked, 'mismatches', bad)
json.dump(out, open(sys.argv[3], 'w'), separators=(',', ':'))
