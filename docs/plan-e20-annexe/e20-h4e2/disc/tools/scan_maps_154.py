"""scan_maps_154.py - corpus scan of data-extracted/data/map_*.json (read-only): which maps place or hold the sprite records that matter to wind 2.
 reports: maps whose Entities place SpriteTableIndex 154 or 24 ; maps whose SpriteRecords hold a record with ProgramTick 65 (C65) or Sector5Id in (24,154) ;
 and ClassA records (MoreFlags & 1) with the number of placements, for the question 'what else does the tornado pull'.
 usage: python -B scan_maps_154.py OUT.json"""
import json,glob,os,sys,re,time
D=r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data"
files=sorted(glob.glob(D+"/map_*.json"),key=lambda p:int(re.search(r'map_(\d+)\.json',p).group(1)) if re.search(r'map_(\d+)\.json$',p) else 10**9)
files=[f for f in files if re.search(r'map_(\d+)\.json$',f)]
out={'maps':{}}
t0=time.time()
for f in files:
    mid=int(re.search(r'map_(\d+)\.json$',f).group(1))
    d=json.load(open(f,encoding='utf-8-sig'))
    si=d['SpriteInfo']
    recs=si['SpriteRecords'] or []
    ents=(si['Entities'] or {}).get('Entities') or []
    info=d['Info']
    rr={}
    for i,x in enumerate(recs):
        if not x: continue
        h=x['Header']
        rr[i]=dict(sid=h['Sector5Id'],C=h['ProgramTick'],mf=h['MoreFlags'],cp=h['CanPickup'],A=h['ProgramLoad'],D=h['ProgramTouch'],E=h['ProgramDeactivate'])
    placed={}
    for e in ents:
        if not e: continue
        placed[e['SpriteTableIndex']]=placed.get(e['SpriteTableIndex'],0)+1
    out['maps'][mid]=dict(slide=info.get('SlideEffectId'),grav=info.get('Gravity'),visc=info.get('ZViscosity'),recs=rr,placed=placed,nents=len(ents))
print('maps',len(files),'time',time.time()-t0)
json.dump(out,open(sys.argv[1],'w'))
