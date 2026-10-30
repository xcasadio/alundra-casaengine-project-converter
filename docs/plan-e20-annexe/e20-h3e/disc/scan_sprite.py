"""scan_sprite.py <type> [<type>...] : the placements of the entity records whose sprite TYPE is the given one, over the 483 maps of data-extracted.
Type rule (EntityRecordMapper.ResolveSpriteType, as the a362 critic confirmed): SpriteDirection bit 7 set = map page, type = SpriteTableIndex | 0x100 ; clear = global page, type = SpriteTableIndex.
Also prints, per map, whether it belongs to the 30 maps of the chain.  Own script of the h3e reading."""
import sys, os, json, glob, re, collections
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'h3critic', 'run'))
from my_maps import DATA

CHAIN = [389, 390, 476, 478, 392, 391, 416, 163, 162, 165, 164, 172, 169, 170, 171, 173, 174, 175, 10, 179, 176, 177, 178, 180, 181, 182, 135, 183, 184, 185]
want = {int(a, 0) for a in sys.argv[1:]}
per = collections.defaultdict(list)
for f in glob.glob(DATA + 'map_*.json'):
    mm = re.search(r'map_(\d+)\.json$', f)
    if not mm:
        continue
    mid = int(mm.group(1))
    try:
        d = json.load(open(f, encoding='utf-8-sig'))
    except Exception:
        continue
    if 'SpriteInfo' not in d:
        continue
    ents = d['SpriteInfo']['Entities']['Entities']
    for i, e in enumerate(ents):
        if e is None:
            continue
        t = (e['SpriteTableIndex'] | 0x100) if (e['SpriteDirection'] & 0x80) else e['SpriteTableIndex']
        if t in want:
            per[(mid, t)].append((i, e['IsEnabled'], e['XPos'], e['YPos'], e['Height'], e['SpriteDirection'] & 0x40, e['Contents']))
for (mid, t), v in sorted(per.items()):
    print('map %3d%s type %d: %d placements %s' % (mid, ' [CHAIN]' if mid in CHAIN else '', t, len(v), v[:12]))
print('maps:', sorted({m for (m, t) in per}))
print('on the chain:', sorted({m for (m, t) in per if m in CHAIN}))
