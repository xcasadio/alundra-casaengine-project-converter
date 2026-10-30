import json, re, glob
P='D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/'
d=json.load(open(P+'map_402.json',encoding='utf-8'))
sr=d['SpriteInfo']['SpriteRecords']
print([ (i,list(r.keys())[:12]) for i,r in enumerate(sr) if r][:2])
ents=d['SpriteInfo']['Entities']['Entities']
print(len(ents), ents[0])
