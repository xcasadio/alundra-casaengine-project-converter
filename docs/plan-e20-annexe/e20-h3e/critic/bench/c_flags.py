"""c_flags.py FID... : independent scan of every program of every map for ANY instruction whose operand bytes contain the pair (lo,hi) of a global flag id (hi < 0x80), any opcode.
Own script of the critic.  Prints map, slot[program], pc, opcode name, raw bytes."""
import sys, json, glob, re
from my_maps import SIZES, DATA, programs, decode
want={int(a) for a in sys.argv[1:]}
files=sorted(glob.glob(DATA+'map_*.json'), key=lambda s:int(re.search(r'map_(\d+)\.json$',s).group(1)) if re.search(r'map_(\d+)\.json$',s) else -1)
n=0
for f in files:
    m=re.search(r'map_(\d+)\.json$',f)
    if not m: continue
    mid=int(m.group(1))
    try: d=json.load(open(f,encoding='utf-8-sig'))
    except Exception: continue
    if 'SpriteInfo' not in d: continue
    n+=1
    codes,tabs,offs=programs(d)
    seen=set()
    for nm,t in tabs.items():
        for pi,off in enumerate(t):
            if off<=0 or off>=len(codes): continue
            nxt=[o for o in offs if o>off]; end=nxt[0] if nxt else len(codes)
            for (p,op,raw,name) in decode(codes,off,end):
                if raw is None: break
                if (p,) in seen: continue
                seen.add((p,))
                for k in range(1,len(raw)-1):
                    fid=raw[k]+256*raw[k+1]
                    if raw[k+1]<0x80 and fid in want:
                        print('map %3d %s[%d] pc %5d op %02x %-34s flag %d raw %s'%(mid,nm,pi,p,op,name,fid,list(raw)))
print('maps scanned',n)
