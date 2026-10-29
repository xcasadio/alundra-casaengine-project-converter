import sys
sys.path.insert(0,r"C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4e2/h4o")
import wind2_lib as L
import spellworld as S, world as W, trace_targets as T
from machine import M32
m,STATS,placed=S.make(item=None,mp=4,mpmax=4,indices=(1,2,16,17,19,20,21,22,23,24,25,154))
m.poke(0x80134368+0x48,0xFFFFFFFF)
for i in range(1,64):
    m.poke(L.ent(i),i); m.poke(L.ent(i)+0x48,0xFFFFFFFF)
tg=T.spawn_global(m,25,160,100); m.poke(tg+0x6C,m.peek(tg+0x6C)|1); m.poke(tg+0x14,5000)
t154=T.spawn_global(m,154,100,100)
print('154 slot',L.slot_of(t154),'type',m.peeks(t154+0x68),'flags %x'%m.peek(t154+0x6C),'status',m.peeks(t154+0x10),'+1C4 %08x +1C8 %08x'%(m.peek(t154+0x1C4),m.peek(t154+0x1C8)))
m.uninit_reads.clear()
pad=W.Pad()
for t in range(1,12):
    m.tick_no=t
    W.tick(m,pad,0,check_pad=False)
    e=L.snap_entity(m,L.slot_of(t154)); g=L.snap_entity(m,L.slot_of(tg))
    print(t,'154:st',e['status'],'atk %08x'%(e['atk'] & M32),'anim',e['anim_t'],e['animend'],' tgt: x=%.2f y=%.2f adj=%d,%d 1d0=%d'%(g['x']/65536,g['y']/65536,g['adjx'],g['adjy'],g['c1d0']))
print('uninit reads',sorted(m.uninit_reads.items())[:10])
p=m.peek(t154+0x1C8)
print('1C8 ptr',hex(p),'bytes at ptr',[m.peek(p)&0xFF] if p else None)
