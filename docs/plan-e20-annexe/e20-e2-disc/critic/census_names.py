import json, glob, collections, re, os
root = r'D:/development/repo/alundra-casaengine-project-converter/data-extracted/data'
files = [p for p in glob.glob(root + '/map_*.json') if re.search(r'map_(\d+)\.json$', p)]
per = collections.defaultdict(collections.Counter)
for p in files:
    mid = int(re.search(r'map_(\d+)\.json$', p).group(1))
    d = json.load(open(p, encoding='utf-8'))
    for t in d['Map']['MapTiles']:
        s = (t['GroundProperty'] >> 1) & 7
        if s in (1, 2, 3):
            per[s][mid] += 1
# names from the exported project folders "<name>-<id>"
names = {}
base = r'D:/development/repo/alundra-casaengine-project-converter/alundra-project/Maps'
for dirpath, dirs, fs in os.walk(base):
    depth = dirpath[len(base):].count(os.sep)
    if depth == 2:
        m = re.search(r'-(\d+)$', os.path.basename(dirpath))
        if m: names[int(m.group(1))] = os.path.basename(dirpath)
        dirs[:] = []
for s in (1, 2, 3):
    top = per[s].most_common(8)
    print('slope', s, [(m, c, names.get(m, '?')) for m, c in top])
