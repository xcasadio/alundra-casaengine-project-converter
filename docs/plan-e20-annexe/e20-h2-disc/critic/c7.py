import json, re, glob, collections
P='D:/development/repo/alundra-casaengine-project-converter/data-extracted/data/'
SZ={}
for m in re.finditer(r'\{\s*0x([0-9A-Fa-f]{2}),\s*new\((\d+),\s*"([^"]*)"\)', open('D:/development/repo/alundra-casaengine-project-converter/Alundra/Events/EventOpcodeSizeTable.cs',encoding='utf-8').read()):
    SZ[int(m.group(1),16)]=int(m.group(2))
TABLES=('EventCodesATable','EventCodesBTable','EventCodesCTable','EventCodesDTable','EventCodesETable','EventCodesFTable')
res=collections.defaultdict(list)
for fp in sorted(glob.glob(P+'map_*.json')):
    mm=re.search(r'map_(\d+)\.json$',fp)
    if not mm: continue
    mid=int(mm.group(1)); d=json.load(open(fp,encoding='utf-8'))
    si=d['SpriteInfo']; st=si['SpriteTable']
    for i,e in enumerate(si['Entities']['Entities']):
        if not e: continue
        t=e['SpriteTableIndex']
        if t in (62,70) and st[t]==-1: res[t].append((mid,'placed',i,e['XPos'],e['YPos'],e.get('IsEnabled')))
    ec=si['EventCodes']; codes=ec.get('Codes') or []
    starts=sorted({o for k in TABLES for o in (ec.get(k) or []) if 0<o<len(codes)})
    nxt={x:(starts[i+1] if i+1<len(starts) else len(codes)) for i,x in enumerate(starts)}
    for s in starts:
        pc=s
        while pc<nxt[s]:
            op=codes[pc]; sz=SZ.get(op,0)
            if sz<=0: break
            if op in (0x8A,0x8B):
                idx=codes[pc+1]
                t=idx
                if t in (62,70) and st[t]==-1: res[t].append((mid,'spawn%02x'%op,pc,idx))
            pc+=sz
for k,v in res.items():
    print(k,len(v)); 
    for x in v: print('  ',x)
