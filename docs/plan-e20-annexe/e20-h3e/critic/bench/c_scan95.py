"""c_scan95.py : every 0x95 site and every 0x82 [0x23] (bomb gift) site in all maps; also the 0x8B [..,105-like] births after them.  Own script of the critic."""
import sys, json, glob, re, collections
from my_maps import DATA, programs, decode
CHAIN=[389,390,476,478,392,391,416,163,162,165,164,172,169,170,171,173,174,175,10,179,176,177,178,180,181,182,135,183,184,185]
sites95=collections.defaultdict(list); gift=[]
for f in glob.glob(DATA+'map_*.json'):
    m=re.search(r'map_(\d+)\.json$',f)
    if not m: continue
    mid=int(m.group(1))
    try: d=json.load(open(f,encoding='utf-8-sig'))
    except Exception: continue
    if 'SpriteInfo' not in d: continue
    codes,tabs,offs=programs(d)
    seen=set()
    for nm,t in tabs.items():
        for pi,off in enumerate(t):
            if off<=0 or off>=len(codes): continue
            nxt=[o for o in offs if o>off]; end=nxt[0] if nxt else len(codes)
            for (p,op,raw,name) in decode(codes,off,end):
                if raw is None: break
                if p in seen: continue
                seen.add(p)
                if op==0x95: sites95[mid].append((nm,pi,p,tuple(raw[1:])))
                if op==0x82 and raw[1]==0x23: gift.append((mid,nm,pi,p))
print('maps with a 0x95 site:',len(sites95),'sites:',sum(len(v) for v in sites95.values()))
byparam=collections.Counter()
for mid,v in sites95.items():
    for s in v: byparam[s[3][3:]]+=1   # sizes/unused/mask/idx
print('by (wx,hy,unused,maskLo,maskHi,idx):',dict(byparam))
rock=[(mid,s) for mid,v in sorted(sites95.items()) for s in v if s[3][3:]==(3,3,2,8,8,3)]
print('rock-pattern sites (3,3,2,8,8,3):',len(rock),'in maps',sorted({mid for mid,_ in rock}))
print('on the chain:',[mid for mid in sorted(sites95) if mid in CHAIN], ' sites95 detail on chain:',{mid:sites95[mid] for mid in sites95 if mid in CHAIN})
print('bomb gift 0x82 [0x23] sites:',gift)
print('  on chain:',[g for g in gift if g[0] in CHAIN])
print('all 0x95 sites not matching the rock pattern:')
for mid,v in sorted(sites95.items()):
    for s in v:
        if s[3][3:]!=(3,3,2,8,8,3): print('  map',mid,s)
