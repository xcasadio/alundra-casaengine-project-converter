import json, collections
d = json.load(open(r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/map_10.json", encoding='utf-8-sig'))
by = {(t['TileX'], t['TileY']): t for t in d['Map']['MapTiles'] if t}
print('tile keys:', list(next(iter(by.values())).keys()))
print('GroundProperty values in the whole map:', collections.Counter(t['GroundProperty'] for t in by.values()).most_common(12))
print('rows 24..34 (Y) x cols 3..14 (X): "H/walk/gp"')
for row in range(24, 35):
    print('y%2d ' % row + ' '.join('%2d/%x/%02x' % (by[(c,row)]['Height'], by[(c,row)]['Walkability'], by[(c,row)]['GroundProperty']) if (c,row) in by else '  --   ' for c in range(3, 15)))
