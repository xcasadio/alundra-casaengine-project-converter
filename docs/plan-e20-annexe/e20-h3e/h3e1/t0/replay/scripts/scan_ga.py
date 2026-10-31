import sys, json
sys.path.insert(0, 'r2-m10/bench')
import my_maps as M
for name in ('map_alundra.json', 'map_10.json'):
    d = json.load(open(M.DATA + name, encoding='utf-8-sig'))
    codes, tabs, offs = M.programs(d)
    hits = []
    for nm, t in tabs.items():
        for pi, off in enumerate(t):
            if off <= 0 or off >= len(codes): continue
            nxt = [o for o in offs if o > off]
            end = nxt[0] if nxt else len(codes)
            for (p, op, raw, nm2) in M.decode(codes, off, end):
                if raw is None: break
                if op in (0x87, 0x95):
                    hits.append((nm, pi, p, hex(op), list(raw)))
    print(name, 'programs with 0x87/0x95:', len(hits))
    for h in hits: print('  ', h)
