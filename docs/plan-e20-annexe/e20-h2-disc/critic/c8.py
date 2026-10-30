import json, re, collections
P='D:/development/repo/alundra-casaengine-project-converter/'
SZ={}
for m in re.finditer(r'\{\s*0x([0-9A-Fa-f]{2}),\s*new\((\d+),\s*"([^"]*)"\)', open(P+'Alundra/Events/EventOpcodeSizeTable.cs',encoding='utf-8').read()):
    SZ[int(m.group(1),16)]=int(m.group(2))
TABLES=('EventCodesATable','EventCodesBTable','EventCodesCTable','EventCodesDTable','EventCodesETable','EventCodesFTable')
mid=10
d=json.load(open(P+'data-extracted/data/map_%d.json'%mid,encoding='utf-8'))
ec=d['SpriteInfo']['EventCodes']; codes=ec['Codes']
starts={}
for k in TABLES:
    for i,o in enumerate(ec[k]):
        if 0<o<len(codes): starts[o]=k[10]+'[%d]'%i
ss=sorted(starts)
nxt={x:(ss[i+1] if i+1<len(ss) else len(codes)) for i,x in enumerate(ss)}
for s in ss:
    pc=s
    while pc<nxt[s]:
        op=codes[pc]; sz=SZ.get(op,0)
        if sz<=0: break
        if op in (0x40,0x41,0x2C,0x2D,0x2E,0x2F):
            print(starts[s],pc,hex(op),list(codes[pc+1:pc+sz]))
        pc+=sz
print('MapEvents:')
for i,r in enumerate(d['SpriteInfo']['MapEvents']['Records']):
    if r and r['EventCodesBIndex'] in (13,14,12,15): print(i,r)
