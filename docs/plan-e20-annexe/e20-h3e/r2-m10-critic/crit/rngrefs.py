import sys, struct
sys.path.insert(0, r'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m10-critic/h3critic/run')
import exelib
D = exelib.DATA
n = (len(D) - 0x800) // 4
W = [struct.unpack_from('<I', D, 0x800 + 4*k)[0] for k in range(n)]
for k, w in enumerate(W):
    if w >> 16 == 0x3C02 or (w >> 26) == 0x0F:
        if (w & 0xFFFF) == 0x8009:
            for j in range(k+1, min(k+6, n)):
                w2 = W[j]
                if (w2 >> 26) in (0x09, 0x23, 0x2B) and (w2 & 0xFFFF) == 0x8708:
                    print('ref 0x80098708 at %08x (lui) / %08x' % (exelib.T_ADDR + 4*k, exelib.T_ADDR + 4*j))
