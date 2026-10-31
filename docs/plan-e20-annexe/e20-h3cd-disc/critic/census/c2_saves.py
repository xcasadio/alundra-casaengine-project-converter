"""Critic census of tools/Saves/*.sav: beans (item 31, counter index 63), the equipped item, the map, vs the maps with a magic pot. Read-only."""
import json, glob, os, sys
sys.stdout.reconfigure(encoding='utf-8')
POT = {12,14,15,17,60,77,139,144,145,342,356,380,407,431,439,447}
n = 0; with_beans = 0; rows = []
for f in sorted(glob.glob('D:/development/repo/alundra-casaengine-project-converter/tools/Saves/*.sav')):
    try:
        d = json.load(open(f, encoding='utf-8-sig'))['data']
    except Exception as e:
        print('ERR', f, e); continue
    n += 1
    noi = d['numberOfItems']
    beans = noi[2*31+1]
    if beans: with_beans += 1
    item = d['playerStats']['itemId']
    mp = d['initialMapId']
    if mp in POT or item == 31:
        rows.append((os.path.basename(f), mp, 'beans=%d' % beans, 'itemId=%d' % item, (d['cameraTileX'], d['cameraTileY'], d['cameraTileZ'])))
print('saves', n, 'with beans', with_beans)
for r in rows: print(r)
