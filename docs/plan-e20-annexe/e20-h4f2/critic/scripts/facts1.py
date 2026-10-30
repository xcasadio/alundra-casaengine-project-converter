import cx
from cx import *
print('TA',hex(TA),'TS',hex(TS))
# tables
for base in (0x80023544,0x8002357C):
    a=base; print(hex(base))
    while True:
        t=u16(a)
        if t==0xFFFF: print('  sentinel',hex(a)); break
        print('  ',t,[s16(a+2+2*i) for i in range(6)]); a+=14
print('wrapper table 0x800235F4 (item-0x1F -> addr)')
for i in range(20): print(' ',hex(0x1f+i),i,hex(u32(0x800235F4+4*i)))
print('cancel table 0x800233EC')
for i in range(20): print(' ',hex(0x1f+i),i,hex(u32(0x800233EC+4*i)))
print('xa track byte table 0x80023365+0x2e', u8(0x80023365+0x2e), '2d:',u8(0x80023365+0x2d))
