import struct
P=r"D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE"
D=open(P,'rb').read()
assert D[:8]==b'PS-X EXE'
PC,GP,TA,TS=struct.unpack_from('<IIII',D,0x10)
def off(a): 
    assert TA<=a<TA+TS,(hex(a))
    return a-TA+0x800
def u32(a): return struct.unpack_from('<I',D,off(a))[0]
def s32(a): return struct.unpack_from('<i',D,off(a))[0]
def u16(a): return struct.unpack_from('<H',D,off(a))[0]
def s16(a): return struct.unpack_from('<h',D,off(a))[0]
def u8(a): return D[off(a)]
if __name__=='__main__':
    print(hex(TA),hex(TS))
    # water tables
    for base in (0x80023544,0x8002357C):
        print(hex(base))
        a=base
        while True:
            t=u16(a)
            if t==0xFFFF: print(' sentinel at',hex(a)); break
            print(' ',t,[s16(a+2+2*i) for i in range(6)]); a+=14
    # cancel table
    for i in range(0,20):
        print(i, hex(0x1f+i), hex(u32(0x800233ec+4*i)))
