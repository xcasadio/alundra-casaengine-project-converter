"""Corpus loader for the extracted maps: decodes every event program with the DLL's opcode size table.
Read-only.  Used by the other t2-cape scripts (import corpus)."""
import json, re, glob, os, collections

P = 'D:/development/repo/alundra-casaengine-project-converter/'
SIZES = {}
for m in re.finditer(r'\{\s*0x([0-9A-Fa-f]{2}),\s*new\((\d+),\s*"([^"]*)"\)',
                     open(P + 'Alundra/Events/EventOpcodeSizeTable.cs', encoding='utf-8').read()):
    SIZES[int(m.group(1), 16)] = (int(m.group(2)), m.group(3))

TABLES = ('EventCodesATable', 'EventCodesBTable', 'EventCodesCTable', 'EventCodesDTable', 'EventCodesETable', 'EventCodesFTable')

_cache = {}


def map_ids():
    out = []
    for fp in glob.glob(P + 'data-extracted/data/map_*.json'):
        mm = re.search(r'map_(\d+)\.json$', fp)
        if mm:
            out.append(int(mm.group(1)))
    return sorted(out)


def load_map(mid):
    if mid in _cache:
        return _cache[mid]
    d = json.load(open(P + 'data-extracted/data/map_%d.json' % mid, encoding='utf-8'))
    _cache[mid] = d
    return d


def programs(mid, d=None):
    """yield (table_letter, index_in_table, start, end, codes)"""
    d = d or load_map(mid)
    si = d.get('SpriteInfo')
    if not si or not isinstance(si.get('EventCodes'), dict):
        return
    ec = si['EventCodes']
    codes = ec.get('Codes') or []
    starts = set()
    for k in TABLES:
        for o in ec.get(k) or []:
            if 0 < o < len(codes):
                starts.add(o)
    starts = sorted(starts)
    nxt = {s: (starts[i + 1] if i + 1 < len(starts) else len(codes)) for i, s in enumerate(starts)}
    for k in TABLES:
        for idx, o in enumerate(ec.get(k) or []):
            if 0 < o < len(codes):
                yield k[10], idx, o, nxt[o], codes


def decode(codes, start, end):
    """yield (pc, op, operands) -- linear sweep; stops at an undecodable opcode"""
    pc = start
    while pc < end and pc < len(codes):
        op = codes[pc]
        sz = SIZES.get(op, (0, ''))[0]
        if sz <= 0:
            return
        yield pc, op, tuple(codes[pc + 1: pc + sz])
        pc += sz


def all_ops():
    """yield (mid, table, idx, pc, op, operands)"""
    for mid in map_ids():
        d = load_map(mid)
        for t, i, s, e, codes in programs(mid, d):
            for pc, op, ops in decode(codes, s, e):
                yield mid, t, i, pc, op, ops


def names():
    p = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'mapnames.json')
    return {int(k): v for k, v in json.load(open(p, encoding='utf-8')).items()}
