import sys, struct
sys.path.insert(0,'mine')
import cdis
tgt = int(sys.argv[1],16)
w = ((0x03<<26) | ((tgt>>2)&0x3FFFFFF)) | 0  # jal
jal = (0x0C000000 | ((tgt >> 2) & 0x3FFFFFF))
n = (len(cdis.D)-0x800)//4
out=[]
for i in range(n):
    if struct.unpack_from('<I', cdis.D, 0x800+4*i)[0]==jal:
        out.append(cdis.T+4*i)
print(' '.join('%08x'%a for a in out))
