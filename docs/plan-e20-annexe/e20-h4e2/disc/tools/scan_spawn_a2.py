"""scan_spawn_a2.py - every call site of SpawnWarpEntity (jal 0x80039F58) and how the sprite index (a2 = $6) and the bank flag (a1 = $5) are produced, read back up to 24 instructions (basic-block-blind heuristic, as e20-h4/work/scan_spawn_sprites.py).
Also lists the callers of the wrappers that forward to it. Read-only. usage: python -B scan_spawn_a2.py"""
import struct,capstone,sys
sys.path.insert(0,r"C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4e2/tools")
import mydis as D
md=D.md
T=0x80039F58
def ins(a):
    r=list(md.disasm(D.DATA[D.off(a):D.off(a)+4],a)); return r[0] if r else None
sites=[]
for a in range(0x80020000,0x800CA800,4):
    w=D.u32(a)
    if (w>>26)==3 and (((a+4)&0xF0000000)|((w&0x3FFFFFF)<<2))==T: sites.append(a)
print(len(sites),'sites')
def src(reg,s):
    """what writes register reg last before s (looking back 24 instr incl. the delay slot after the jal)"""
    for k in range(1,25):
        for a in ([s+4] if k==1 else [])+[s-4*(k-1)-(0 if k>1 else 4)]:
            pass
    res=None
    cands=[s+4]+[s-4*k for k in range(1,25)]
    for a in cands:
        x=ins(a)
        if x is None: continue
        ops=x.op_str.replace(' ','').split(',')
        if not ops or ops[0]!=reg: continue
        if x.mnemonic in ('addiu','ori') and ops[1]=='$zero': return ('imm',int(ops[2],0),a)
        return (x.mnemonic,x.op_str,a)
    return None
import collections
cnt=collections.Counter()
rows=[]
for s in sites:
    a2=src('$a2',s); a1=src('$a1',s)
    rows.append((s,a1,a2))
    if a2 and a2[0]=='imm': cnt[a2[1]]+=1
    else: cnt['dyn']+=1
print(sorted(((k if k!='dyn' else 9999),n) for k,n in cnt.items()))
for s,a1,a2 in rows:
    if not (a2 and a2[0]=='imm'):
        print('%08X  a1=%s  a2=%s'%(s,a1,a2))
print('--- immediate ones with value in 150..160 or 24:')
for s,a1,a2 in rows:
    if a2 and a2[0]=='imm' and a2[1] in (24,150,151,152,153,154,155): print('%08X a1=%s a2=%s'%(s,a1,a2))
