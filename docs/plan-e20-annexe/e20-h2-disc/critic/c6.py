import json, re, sys
P='D:/development/repo/alundra-casaengine-project-converter/'
SZ={};NM={}
for m in re.finditer(r'\{\s*0x([0-9A-Fa-f]{2}),\s*new\((\d+),\s*"([^"]*)"\)', open(P+'Alundra/Events/EventOpcodeSizeTable.cs',encoding='utf-8').read()):
    SZ[int(m.group(1),16)]=int(m.group(2)); NM[int(m.group(1),16)]=m.group(3)
mid=int(sys.argv[1]); tab=sys.argv[2]; idx=int(sys.argv[3]); lo=int(sys.argv[4]); hi=int(sys.argv[5])
d=json.load(open(P+'data-extracted/data/map_%d.json'%mid,encoding='utf-8'))
ec=d['SpriteInfo']['EventCodes']; codes=ec['Codes']
start=ec['EventCodes%sTable'%tab][idx]
print('program start',start,'len codes',len(codes))
starts=sorted({o for k in ec if k.endswith('Table') for o in ec[k] if 0<o<len(codes)})
nxt=[s for s in starts if s>start]
end=nxt[0] if nxt else len(codes)
print('end',end)
pc=start
while pc<end:
    op=codes[pc]; sz=SZ.get(op,0)
    if sz<=0: print('undecodable',pc,op); break
    if lo<=pc<=hi:
        print(pc, hex(op), NM.get(op), list(codes[pc+1:pc+sz]))
    pc+=sz
