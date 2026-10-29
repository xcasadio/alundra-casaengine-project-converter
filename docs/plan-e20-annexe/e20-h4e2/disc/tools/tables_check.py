"""tables_check.py - the sin/cos tables of C65 read from ALUN_CD.EXE (256 s16 each at 0x800204F0 and 0x800206F0) against sin256[i] = trunc(256 sin(2 pi i/256)), cos256[i] = sin256[(i+64)&255]; the 32-direction tables 0x80023654/0x80023694 used by the cancel;
the XA byte table; read-only."""
import math,struct,sys
import mydis as D
sin=[D.s16(0x800204F0+2*i) for i in range(256)]
cos=[D.s16(0x800206F0+2*i) for i in range(256)]
ok_sin=all(sin[i]==int(256*math.sin(2*math.pi*i/256)) for i in range(256))
ok_cos=all(cos[i]==sin[(i+64)&255] for i in range(256))
print('sin256 == trunc(256 sin):',ok_sin,'  cos256 == sin256[(i+64)&255]:',ok_cos)
bad=[(i,sin[i],int(256*math.sin(2*math.pi*i/256))) for i in range(256) if sin[i]!=int(256*math.sin(2*math.pi*i/256))]
print('mismatches vs trunc:',bad[:5],len(bad))
print('sin[0..8]',sin[:9],'sin[64]',sin[64],'sin[128]',sin[128],'sin[192]',sin[192],'min/max',min(sin),max(sin))
print('entries read by C65 (8*idx, idx 0..31): cos',[cos[8*i] for i in range(32)])
print('                                        sin',[sin[8*i] for i in range(32)])
print('push X (cos*3<<8) per idx:',[ (cos[8*i]*3)<<8 for i in range(32)])
print('push Y (sin<<9)    per idx:',[ sin[8*i]<<9 for i in range(32)])
tx=[D.s16(0x80023654+2*i) for i in range(32)]; ty=[D.s16(0x80023694+2*i) for i in range(32)]
print('TABX 0x80023654',tx); print('TABY 0x80023694',ty)
print('XA byte table 0x80023365..',[D.u8(0x80023365+i) for i in range(0x2B,0x33)])
# the dispatch tables
for a,n,nm in ((0x800235F4,20,'pilot table'),(0x800233EC,20,'cancel table')):
    print(nm,[hex(D.u32(a+4*i)) for i in range(n)])
