import mdis as m, struct, re
from capstone import *
md = m.md
def words(a, n): return m.D[m.off(a):m.off(a)+4*n]
target = 0x80039F58
jal = 0x0C000000 | ((target >> 2) & 0x03FFFFFF)
sites = []
for i in range((len(m.D) - 0x800)//4):
    w = struct.unpack_from('<I', m.D, 0x800 + 4*i)[0]
    if w == jal: sites.append(m.TA + 4*i)
print(len(sites), "sites")
res = []
for s in sites:
    # disassemble the 14 instructions before the jal + delay slot
    start = s - 4*14
    ins = list(md.disasm(words(start, 16), start))
    a2 = None; a1 = None
    # walk backwards to find the last write to $a2 ($6) and $a1 ($5) before the jal (consider delay slot at s+4 too)
    cand = [x for x in ins if x.address <= s + 4]
    def lastwrite(reg):
        for x in reversed(cand):
            if x.mnemonic in ('addiu', 'ori', 'li') and x.op_str.startswith(reg + ','):
                return x.mnemonic, x.op_str, hex(x.address)
            if x.mnemonic in ('move', 'lw', 'lbu', 'lhu', 'lb', 'lh', 'addu', 'subu', 'andi', 'sll', 'srl', 'or', 'lui') and x.op_str.startswith(reg + ','):
                return x.mnemonic, x.op_str, hex(x.address)
        return None
    res.append((s, lastwrite('$a1'), lastwrite('$a2')))
const24 = []
for s, a1, a2 in res:
    txt = ""
    if a2 and a2[0] == 'addiu' and '$zero' in a2[1]:
        v = int(a2[1].split(',')[-1], 0)
        txt = "const %d" % v
        if v in (24, 154): const24.append((hex(s), a1, a2))
    print(hex(s), "a1=", a1[1] if a1 else None, "| a2=", a2[:2] if a2 else None, txt)
print("sites with const a2 == 24 or 154:", const24)
