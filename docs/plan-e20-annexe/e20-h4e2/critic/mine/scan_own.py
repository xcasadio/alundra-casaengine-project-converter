import json, glob, re, sys, collections
D = r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data"
files = [f for f in glob.glob(D + "/map_*.json") if re.search(r'map_(\d+)\.json$', f)]
out = {}
for f in files:
    mid = int(re.search(r'map_(\d+)\.json$', f).group(1))
    d = json.load(open(f, encoding='utf-8-sig'))
    si = d['SpriteInfo']
    recs = si['SpriteRecords'] or []
    ents = (si['Entities'] or {}).get('Entities') or []
    st = si.get('SpriteTable')
    rr = {}
    for i, x in enumerate(recs):
        if not x: continue
        h = x['Header']
        a = x['AnimSets'][0] if x.get('AnimSets') else None
        rr[i] = dict(sid=h['Sector5Id'], C=h['ProgramTick'], mf=h['MoreFlags'], cp=h['CanPickup'], A=h['ProgramLoad'], D=h['ProgramTouch'], E=h['ProgramDeactivate'], fps=h['FlagsPortraitShadowType'])
    placed = collections.Counter(e['SpriteTableIndex'] for e in ents if e)
    out[mid] = dict(recs=rr, placed=dict(placed), st=st if isinstance(st, list) else None, nents=len(ents), info={k: d['Info'].get(k) for k in ('SlideEffectId', 'Gravity', 'ZViscosity')})
json.dump(out, open(sys.argv[1], 'w'))
print("maps", len(out))
