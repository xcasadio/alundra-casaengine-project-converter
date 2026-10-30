import json
d = json.load(open(r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/map_10.json", encoding='utf-8-sig'))
si = d['SpriteInfo']
ents = si['Entities']['Entities']
print(len(ents), 'entities; keys of entity:', [k for k in (ents[0] or next(e for e in ents if e)).keys()])
for i, e in enumerate(ents):
    if not e: continue
    print(i, 'win', (e['XMin'], e['YMin'], e['XMax'], e['YMax']), 'en', e['IsEnabled'], 'dir', hex(e['SpriteDirection']), 'spr', e['SpriteTableIndex'], 'pos', (e['XPos'], e['YPos'], e['Height']), 'ABCDEF', (e['EventCodesA_LoadIndex'], e['EventCodesB_MapIndex'], e['EventCodesC_TickIndex'], e['EventCodesD_TouchIndex'], e['EventCodesE_DeactivateIndex'], e['EventCodesF_InteractIndex']), 'c', e['Contents'], '_10', e['_10'])
