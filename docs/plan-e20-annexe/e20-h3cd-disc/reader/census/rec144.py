import sys, json
sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, r'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-feedback/h3c-beans/tools/corpus')
import m
mp = m.Map(144)
for r in mp.records:
    if int(r['Index']) in (42, 43):
        print(json.dumps({k: r[k] for k in ('Index','EntityName','SpriteTableIndex','XPos','YPos','Height','Contents','_10','EventCodesA_LoadIndex','EventCodesC_TickIndex','EventCodesF_InteractIndex','SpriteDirection')}, ensure_ascii=False))
print('B table', mp.T['B'], 'portals', [ (p.get('Index'), p.get('ArrivalMap', p.get('TargetMapId')) ) for p in mp.portals][:6])
print('first portal keys', list(mp.portals[0].keys()) if mp.portals else None)
