import json, re, glob, collections
P='D:/development/repo/alundra-casaengine-project-converter/'
SZ={}
for m in re.finditer(r'\{\s*0x([0-9A-Fa-f]{2}),\s*new\((\d+),\s*"([^"]*)"\)', open(P+'Alundra/Events/EventOpcodeSizeTable.cs',encoding='utf-8').read()):
    SZ[int(m.group(1),16)]=int(m.group(2))
TABLES=('EventCodesATable','EventCodesBTable','EventCodesCTable','EventCodesDTable','EventCodesETable','EventCodesFTable')
hits=collections.defaultdict(list)
for fp in sorted(glob.glob(P+'data-extracted/data/map_*.json')):
    mm=re.search(r'map_(\d+)\.json$',fp)
    if not mm: continue
    mid=int(mm.group(1))
    d=json.load(open(fp,encoding='utf-8'))
    ec=d['SpriteInfo'].get('EventCodes')
    if not isinstance(ec,dict): continue
    codes=ec.get('Codes') or []
    starts=set()
    names={}
    for k in TABLES:
        for i,o in enumerate(ec.get(k) or []):
            if 0<o<len(codes): starts.add(o); names.setdefault(o,'%s[%d]'%(k[10],i))
    starts=sorted(starts)
    nxt={x:(starts[i+1] if i+1<len(starts) else len(codes)) for i,x in enumerate(starts)}
    for s in starts:
        pc=s
        while pc<nxt[s]:
            op=codes[pc]; sz=SZ.get(op,0)
            if sz<=0: break
            v=codes[pc:pc+sz]
            if op in (0x82,0x83,0x84) and v[1] in (32,40):
                hits[(op,v[1])].append((mid,names[s],pc,tuple(v)))
            pc+=sz
for k,v in sorted(hits.items()):
    print(hex(k[0]),k[1],len(v))
    for x in v: print('   ',x)
