"""Critic: which sprite headers (maps) use C73, E21, A20, C74; and what the global page (page 0) holds for the beans. Read-only."""
import json, glob, re, sys, os
sys.stdout.reconfigure(encoding='utf-8')
RX = re.compile(r'map_(\d+)\.json$')
ROOT = 'D:/development/repo/alundra-casaengine-project-converter/data-extracted/data'
cnt = {}
for f in glob.glob(ROOT + '/map_*.json'):
    g = f.replace(chr(92), '/')
    if not RX.search(g):
        continue
    mid = int(RX.search(g).group(1))
    d = json.load(open(f, encoding='utf-8'))
    for i, r in enumerate(d['SpriteInfo'].get('SpriteRecords') or []):
        if r is None:
            continue
        h = r['Header']
        for key, val in (('ProgramTick', 73), ('ProgramDeactivate', 21), ('ProgramLoad', 20), ('ProgramTick', 74)):
            if h[key] == val:
                cnt.setdefault((key, val, i, h['Sector5Id']), []).append(mid)
for k, v in sorted(cnt.items()):
    print('map sprite header', k, len(v), v[:12])
for f in sorted(glob.glob(ROOT + '/*.json')):
    g = f.replace(chr(92), '/')
    if RX.search(g):
        continue
    print('non-map json', os.path.basename(f), os.path.getsize(f))
