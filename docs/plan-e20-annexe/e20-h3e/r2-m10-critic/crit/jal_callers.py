import sys, struct
sys.path.insert(0, r'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m10-critic/h3critic/run')
import exelib
tgt = int(sys.argv[1], 16)
w = 0x0C000000 | ((tgt >> 2) & 0x3FFFFFF)
D = exelib.DATA
n = (len(D) - 0x800) // 4
for k in range(n):
    if struct.unpack_from('<I', D, 0x800 + 4*k)[0] == w:
        print('%08x' % (exelib.T_ADDR + 4*k))
