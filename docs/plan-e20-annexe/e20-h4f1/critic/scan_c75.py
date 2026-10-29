import json, glob, os, sys
res={}
files=glob.glob('data-extracted/data/map_*.json')
files=[f for f in files if not f.endswith('_spritesheet.png')]
n=0
for f in sorted(files):
    try:
        d=json.load(open(f,encoding='utf-8-sig'))
    except Exception as e:
        continue
    si=d.get('SpriteInfo') or {}
    recs=si.get('SpriteRecords') or []
    n+=1
    for x in recs:
        if not x: continue
        h=x['Header']
        if h.get('ProgramTick')==75 or h.get('ProgramLoad')==75:
            res.setdefault((os.path.basename(f), h['Sector5Id']),[]).append((h['ProgramLoad'],h['ProgramTick'],h['ProgramTouch'],h['ProgramDeactivate'],h['ProgramInteract']))
print(n,'files scanned')
for k,v in sorted(res.items()): print(k,v)
