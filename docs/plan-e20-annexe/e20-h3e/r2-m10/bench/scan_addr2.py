import struct, sys
import lib
targets = {int(x, 16) for x in sys.argv[1:]}
data = lib.DATA
N = (len(data) - lib.OFF) // 4
words = [struct.unpack_from('<I', data, lib.OFF + 4 * k)[0] for k in range(N)]
NAMES = {0x09: 'addiu', 0x20: 'lb', 0x21: 'lh', 0x23: 'lw', 0x24: 'lbu', 0x25: 'lhu', 0x28: 'sb', 0x29: 'sh', 0x2B: 'sw', 0x0D: 'ori'}
for k, w in enumerate(words):
    if (w >> 26) == 0x0F:
        rt = (w >> 16) & 31
        hi = w & 0xFFFF
        for j in range(k + 1, min(k + 8, N)):
            w2 = words[j]; op2 = w2 >> 26
            if ((w2 >> 21) & 31) != rt: continue
            imm = w2 & 0xFFFF
            if op2 in NAMES:
                simm = imm - 0x10000 if (imm & 0x8000 and op2 != 0x0D) else imm
                a = ((hi << 16) + simm) & 0xFFFFFFFF
                if a in targets:
                    print('%08x: lui @%08x, %s at %08x -> %08x' % (lib.BASE + 4 * k, lib.BASE + 4 * k, NAMES[op2], lib.BASE + 4 * j, a))
            if ((w2 >> 16) & 31) == rt and op2 not in (0x28, 0x29, 0x2B): break
