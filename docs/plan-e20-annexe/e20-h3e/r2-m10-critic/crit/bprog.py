import sys, json
sys.path.insert(0, r'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m10-critic/h3critic/run')
import my_maps as M
d = json.load(open(M.DATA + 'map_10.json', encoding='utf-8-sig'))
ec = d['SpriteInfo']['EventCodes']
codes = ec['Codes']
B = ec['EventCodesBTable']
print('B table', B[:25])
offs = sorted({o for L in 'ABCDEF' for o in ec['EventCodes%sTable' % L] if o > 0})
i = [k for k, o in enumerate(B) if o == 980]
print('B index with offset 980:', i)
end = min(o for o in offs if o > 980)
for p, op, raw, name in M.decode(codes, 980, end):
    print(p, hex(op), name, list(raw) if raw else None)
