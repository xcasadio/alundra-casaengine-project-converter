import json, re, glob, os, collections
P='D:/development/repo/alundra-casaengine-project-converter/'
SZ={}
for m in re.finditer(r'\{\s*0x([0-9A-Fa-f]{2}),\s*new\((\d+),\s*"([^"]*)"\)', open(P+'Alundra/Events/EventOpcodeSizeTable.cs',encoding='utf-8').read()):
    SZ[int(m.group(1),16)]=int(m.group(2))
TABLES=('EventCodesATable','EventCodesBTable','EventCodesCTable','EventCodesDTable','EventCodesETable','EventCodesFTable')
hits=collections.defaultdict(list); ninstr=0; nundec=0
tot_prog=0
for fp in sorted(glob.glob(P+'data-extracted/data/map_*.json')):
    mm=re.search(r'map_(\d+)\.json$',fp)
    if not mm: continue
    mid=int(mm.group(1))
    d=json.load(open(fp,encoding='utf-8'))
    ec=d['SpriteInfo'].get('EventCodes')
    if not isinstance(ec,dict): continue
    codes=ec.get('Codes') or []
    starts=set()
    for k in TABLES:
        for o in ec.get(k) or []:
            if 0<o<len(codes): starts.add(o)
    starts=sorted(starts)
    nxt={x:(starts[i+1] if i+1<len(starts) else len(codes)) for i,x in enumerate(starts)}
    for s in starts:
        tot_prog+=1
        pc=s
        while pc<nxt[s]:
            op=codes[pc]; sz=SZ.get(op,0)
            if sz<=0:
                nundec+=1; break
            ninstr+=1
            v=codes[pc:pc+sz]
            def A(i): return v[i] if i<len(v) else None
            if op==0x1A and 32<=A(1)<=36: hits['1A'].append((mid,pc,A(1)))
            if op==0x59 and 32<=A(2)<=36: hits['59'].append((mid,pc,A(1),A(2)))
            if op==0x5B and 32<=A(2)<=36: hits['5B'].append((mid,pc,A(1),A(2)))
            if op==0xB8 and 32<=A(2)<=36: hits['B8'].append((mid,pc,A(1),A(2)))
            if op==0xB7 and 32<=A(2)<=36: hits['B7'].append((mid,pc,A(1),A(2)))
            if op==0x5F: hits['5F_any'].append((mid,pc,tuple(v)))
            if op==0xB7: hits['B7_any'].append((mid,pc,tuple(v)))
            if op==0x92: hits['92_any'].append((mid,pc,tuple(v)))
            pc+=sz
            if op==0xFF: pass
print('programs',tot_prog,'instr',ninstr,'undecodable stops',nundec)
for k,v in hits.items(): print(k,len(v),v[:6])
