import struct, collections
import lib
data = lib.DATA
N = (len(data) - lib.OFF) // 4
words = [struct.unpack_from('<I', data, lib.OFF + 4 * k)[0] for k in range(N)]
hits = collections.Counter()
for k, w in enumerate(words):
    op = w >> 26
    if op == 0x0F:  # lui
        rt = (w >> 16) & 31
        hi = w & 0xFFFF
        if hi < 0x8000 or hi > 0x8020: continue
        for j in range(k + 1, min(k + 8, N)):
            w2 = words[j]
            op2 = w2 >> 26
            rs = (w2 >> 21) & 31
            if rs != rt: continue
            imm = w2 & 0xFFFF
            if op2 in (0x09, 0x20, 0x21, 0x23, 0x24, 0x25, 0x28, 0x29, 0x2B):  # addiu, lb, lh, lw, lbu, lhu, sb, sh, sw
                simm = imm - 0x10000 if imm & 0x8000 else imm
                a = ((hi << 16) + simm) & 0xFFFFFFFF
                hits[a] += 1
            elif op2 == 0x0D:  # ori
                hits[(hi << 16) | imm] += 1
            if ((w2 >> 16) & 31) == rt and op2 not in (0x28, 0x29, 0x2B): break
rng = sorted(a for a in hits if 0x80150000 <= a < 0x80200000)
# print coarse histogram by 0x1000 pages
pages = collections.Counter(a >> 12 for a in rng)
for p in sorted(pages): print('%08x : %d refs' % (p << 12, pages[p]))
