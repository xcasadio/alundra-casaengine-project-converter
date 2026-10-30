"""Belt / current cells (cell byte 2 'Slope' with bits 0xC0 non zero, 0x80030224..: +0x188 producer) among the sand cells (slope-3, walkability 0x18)."""
import sys, os, json, collections
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus
names = corpus.names()
census = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'gp_census.json')))
print("map | name | sand cells | sand cells with belt bits (byte2&0xC0) | byte2 values on sand belts | belt cells anywhere in the map")
for mid in sorted(int(k) for k in census):
    d = corpus.load_map(mid)
    tiles = d['Map']['MapTiles']
    sand = [t for t in tiles if (((t['GroundProperty'] << 8) & 0xE00) >> 9) == 3]
    sb = [t for t in sand if t['Slope'] & 0xC0]
    allb = [t for t in tiles if t['Slope'] & 0xC0]
    c = collections.Counter(t['Slope'] for t in sb)
    print(mid, '|', names.get(mid), '|', len(sand), '|', len(sb), '|', dict(c), '|', len(allb))
