import json, re, glob, collections
P='D:/development/repo/alundra-casaengine-project-converter/'
SZ={}
for m in re.finditer(r'\{\s*0x([0-9A-Fa-f]{2}),\s*new\((\d+),\s*"([^"]*)"\)', open(P+'Alundra/Events/EventOpcodeSizeTable.cs',encoding='utf-8').read()):
    SZ[int(m.group(1),16)]=int(m.group(2))
TABLES=('EventCodesATable','EventCodesBTable','EventCodesCTable','EventCodesDTable','EventCodesETable','EventCodesFTable')
targets={(199,1),(200,1),(218,0),(196,4),(197,4)}
res=collections.defaultdict(list)
for fp in sorted(glob.glob(P+'data-extracted/data/map_*.json')):
    mm=re.search(r'map_(\d+)\.json$',fp)
    if not mm: continue
    mid=int(mm.group(1)); d=json.load(open(fp,encoding='utf-8'))
    ec=d['SpriteInfo']['EventCodes']; codes=ec.get('Codes') or []
    names={}
    for k in TABLES:
        for i,o in enumerate(ec.get(k) or []):
            if 0<o<len(codes): names.setdefault(o,k[10]+'[%d]'%i)
    ss=sorted(names); nxt={x:(ss[i+1] if i+1<len(ss) else len(codes)) for i,x in enumerate(ss)}
    for s in ss:
        pc=s
        while pc<nxt[s]:
            op=codes[pc]; sz=SZ.get(op,0)
            if sz<=0: break
            if op in (0x05,0x06,0x30,0x31,0x35,0x36) and (codes[pc+1],codes[pc+2]) in targets:
                res[(codes[pc+1],codes[pc+2])].append((mid,names[s],pc,hex(op)))
            pc+=sz
for k,v in sorted(res.items()):
    print(k,len(v), v[:14])
