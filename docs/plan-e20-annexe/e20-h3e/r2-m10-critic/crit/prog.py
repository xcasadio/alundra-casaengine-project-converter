import sys, json
sys.path.insert(0, r'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m10-critic/h3critic/run')
import my_maps as M
d = json.load(open(M.DATA + 'map_10.json', encoding='utf-8-sig'))
ec = d['SpriteInfo']['EventCodes']
codes = ec['Codes']
C = ec['EventCodesCTable']
print('C[75] offset', C[75-0], 'index check: record104 C byte', d['SpriteInfo']['Entities']['Entities'][104]['EventCodesC_TickIndex'])
# the byte 203 = 128+75
off = C[75]
nxt = sorted({o for t in (ec['EventCodes%sTable' % L] for L in 'ABCDEF') for o in t if o > off})[0]
print('C[75] =', off, 'next program offset', nxt)
for p, op, raw, name in M.decode(codes, off, nxt):
    print(p, hex(op), name, list(raw) if raw else None)
for k in (201, 203):
    pass
# other C programs: 201 -> index 73, A: 130 -> idx 2, D: 129/131
for L, idx in (('C', 73), ('A', 2), ('D', 1), ('D', 3), ('A', 8), ('F', 14)):
    t = ec['EventCodes%sTable' % L]
    o = t[idx]
    nxt = sorted({x for tt in (ec['EventCodes%sTable' % LL] for LL in 'ABCDEF') for x in tt if x > o})[0]
    print('---', L, idx, 'off', o, 'end', nxt)
    for p, op, raw, name in M.decode(codes, o, nxt):
        print(' ', p, hex(op), name, list(raw) if raw else None)
