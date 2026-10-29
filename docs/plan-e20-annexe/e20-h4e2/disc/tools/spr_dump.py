"""spr_dump.py - compact dump of a global sprite record (map_alundra.json): header, flags, per anim-dir-0 frame: delay/ticks/start tick/collision box (CollisionData) ; same fields as e20-h4e1/disc/out/sprite22_dump.txt. usage: spr_dump.py IDX [IDX..]"""
import json,sys
MAP=r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/map_alundra.json"
d=json.load(open(MAP,encoding='utf-8-sig'))
recs={}
for x in d['SpriteInfo']['SpriteRecords']:
    if x: recs[x['Header']['Sector5Id']]=x
for a in sys.argv[1:]:
    r=recs[int(a)]; h=r['Header']
    fl=(h['FlagsPortraitShadowType']<<16)|(h['CanPickup']<<8)|h['MoreFlags']
    print("=== sprite %d MoreFlags %d CanPickup %d FPST %d programs A..F %d %d %d %d %d off %d %d %d size %d %d %d BreakEffect %d Contents %d"%(
        h['Sector5Id'],h['MoreFlags'],h['CanPickup'],h['FlagsPortraitShadowType'],h['ProgramLoad'],h['ProgramTick'],h['ProgramTouch'],h['ProgramDeactivate'],h['ProgramInteract'],
        h['OffsetX'],h['OffsetY'],h['OffsetZ'],h['SizeX'],h['SizeY'],h['SizeZ'],h['BreakEffect'],h['Contents']))
    print("   Flags = 0x%X"%fl)
    for si,s in enumerate(r['AnimSets']):
        print("   set %d Speed %d Accel %d IsZForceApplied %d Sfx %d Flags %d"%(si,s['Speed'],s['Acceleration'],s['IsZForceApplied'],s['Sfx'],s['Flags']))
        for ai,an in enumerate(s['PreloadedAnims']):
            fr=an['Frames']; print("    anim-dir %d frames %d"%(ai,len(fr)))
            if ai>0: continue
            t=0; prev=None; start=0; n=0
            for fi,f in enumerate(fr):
                dl=f['Delay']; tk=dl&0x7F
                cd=f.get('CollisionData')
                cs=json.dumps(cd,sort_keys=True) if cd else 'None'
                # compress consecutive equal collision boxes
                if cs!=prev:
                    if prev is not None: print("      frames %d..%d ticks %d..%d collision %s"%(start,fi-1,st,t-1,prev))
                    prev=cs; start=fi; st=t
                t+=tk
            print("      frames %d..%d ticks %d..%d collision %s"%(start,len(fr)-1,st,t-1,prev))
            print("      total ticks",t, " last frame delay 0x%X"%fr[-1]['Delay'], " delays set:",sorted(set(hex(f['Delay']) for f in fr)))
