import sys, struct
sys.path.insert(0, r'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m10-critic/h3critic/run')
import exelib
D = exelib.DATA
n = (len(D) - 0x800) // 4
imm = int(sys.argv[1], 16)
ops = {0x23: 'lw', 0x2B: 'sw', 0x21: 'lh', 0x25: 'lhu', 0x20: 'lb', 0x24: 'lbu'}
for k in range(n):
    w = struct.unpack_from('<I', D, 0x800 + 4*k)[0]
    if (w >> 26) in ops and (w & 0xFFFF) == imm:
        a = exelib.T_ADDR + 4*k
        if a < 0x80100000:
            print('%08x %s' % (a, ops[w >> 26]))
