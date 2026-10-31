import sys
sys.path.insert(0, r'C:\Users\casad\AppData\Roaming\Python\Python314\site-packages')
sys.path.insert(0, '..')
import struct
EXE = r"D:/development/repo/Alundra Remake/Alundra (France)/Alundra (France)_extracted/ALUN_CD.EXE"
data = open(EXE, 'rb').read()
BASE = 0x80020000 - 0x800
def addr(i): return BASE + i
targets = {int(a, 16): a for a in sys.argv[1:]}
n = (len(data) // 4) * 4
for i in range(0x800, n, 4):
    w = struct.unpack_from('<I', data, i)[0]
    if (w >> 26) == 3:  # jal
        t = ((w & 0x03FFFFFF) << 2) | 0x80000000
        if t in targets:
            print('jal %s from %08x' % (targets[t], addr(i)))
    elif (w >> 26) == 2:  # j
        t = ((w & 0x03FFFFFF) << 2) | 0x80000000
        if t in targets:
            print('j   %s from %08x' % (targets[t], addr(i)))
# raw words equal to the addresses (jump tables, function pointer tables)
for t in targets:
    for i in range(0x800, n, 4):
        if struct.unpack_from('<I', data, i)[0] == t:
            print('word %08x at %08x' % (t, addr(i)))
