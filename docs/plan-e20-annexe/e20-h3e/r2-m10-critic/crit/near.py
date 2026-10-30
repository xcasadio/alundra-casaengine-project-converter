import json
d = json.load(open(r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/map_10.json", encoding='utf-8-sig'))
ents = d['SpriteInfo']['Entities']['Entities']
print('records with bit 0x40 (spawned at load in window):', [i for i,e in enumerate(ents) if e and e['SpriteDirection'] & 0x40])
print('records with bit 0x80:', [i for i,e in enumerate(ents) if e and e['SpriteDirection'] & 0x80])
for i, e in enumerate(ents):
    if not e: continue
    px = (e['XPos']*12+12, e['YPos']*8+8)
    if 40 <= px[0] <= 700 and 300 <= px[1] <= 640:
        print(i, px, 'dir %#x' % e['SpriteDirection'], 'spr', e['SpriteTableIndex'], 'h', e['Height'])
print('nonnull records', sum(1 for e in ents if e))
# map events
for i, ev in enumerate(d['SpriteInfo']['MapEvents']['Records']):
    if ev: print('ev', i, ev)
