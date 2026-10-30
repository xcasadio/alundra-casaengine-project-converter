"""scan_flags.py f1 f2 ... : for every map of data-extracted, every program site that sets (5), clears (6) or tests (0x30, 0x31, 0x35, 0x36) one of the given global flags.
A flag operand is (lo, hi) with hi < 0x80 for a global flag (id = lo + 256 * hi); hi >= 0x80 is a map-local flag.  Own script of the h3e reading."""
import sys, os, json, glob, re
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, 'h3critic', 'run'))
from my_maps import SIZES, DATA, programs, decode

want = {int(a) for a in sys.argv[1:]}
NAMES = {5: 'Flag on', 6: 'Flag off', 0x30: 'If flag on', 0x31: 'If flag off', 0x35: 'Wait until flag off', 0x36: 'Wait until flag on'}
for f in sorted([x for x in glob.glob(DATA + 'map_*.json') if re.search(r'map_(\d+)\.json$', x)], key=lambda s: int(re.search(r'map_(\d+)\.json$', s).group(1))):
    mid = int(re.search(r'map_(\d+)\.json', f).group(1))
    try:
        d = json.load(open(f, encoding='utf-8-sig'))
    except Exception:
        continue
    if 'SpriteInfo' not in d:
        continue
    codes, tabs, offs = programs(d)
    ents = d['SpriteInfo']['Entities']['Entities']
    for nm, t in tabs.items():
        for pi, off in enumerate(t):
            if off <= 0 or off >= len(codes):
                continue
            nxt = [o for o in offs if o > off]
            end = nxt[0] if nxt else len(codes)
            for (p, op, raw, name) in decode(codes, off, end):
                if raw is None:
                    break
                if op in NAMES and len(raw) >= 3 and raw[2] < 0x80:
                    fid = raw[1] + 256 * raw[2]
                    if fid in want:
                        print('map %3d %s[%d] pc %5d %-20s flag %d' % (mid, nm, pi, p, NAMES[op], fid))
                if op == 0x33:
                    for k in range(1, len(raw) - 1, 2):
                        fid = raw[k] + 256 * raw[k + 1]
                        if raw[k + 1] < 0x80 and fid in want:
                            print('map %3d %s[%d] pc %5d %-20s flag %d' % (mid, nm, pi, p, 'Check flags on', fid))
