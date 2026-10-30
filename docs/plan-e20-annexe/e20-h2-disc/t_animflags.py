"""Every read of AnimFlags (+0xB4) in the binary, with the mask tested right after.  Read-only."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import scan
TEXT0, N, W = scan.TEXT0, scan.N, scan.W
def dec(w):
    op = w >> 26; rs = (w >> 21) & 31; rt = (w >> 16) & 31; imm = w & 0xFFFF
    return op, rs, rt, imm
rows = []
for i in range(N):
    op, rs, rt, imm = dec(W[i])
    if op == 0x23 and imm == 0xB4:   # lw rt, 0xb4(rs)
        mask = None
        for j in range(1, 5):
            if i + j >= N: break
            o2, rs2, rt2, im2 = dec(W[i + j])
            if o2 == 0x0C and rs2 == rt:   # andi
                mask = im2; break
        rows.append((TEXT0 + 4 * i, scan.func_of(TEXT0 + 4 * i), mask))
for a, f, m in rows:
    print("%08x fn=%08x mask=%s" % (a, f or 0, hex(m) if m is not None else None))
print(len(rows))
