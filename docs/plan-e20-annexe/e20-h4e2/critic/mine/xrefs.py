import mdis as m, struct, sys
def xrefs(target):
    jal = 0x0C000000 | ((target >> 2) & 0x03FFFFFF)
    j = 0x08000000 | ((target >> 2) & 0x03FFFFFF)
    res = []
    n = (len(m.D) - 0x800) // 4
    for i in range(n):
        w = struct.unpack_from('<I', m.D, 0x800 + 4*i)[0]
        a = m.TA + 4*i
        if w == jal: res.append(('jal', a))
        elif w == j: res.append(('j', a))
        elif w == target: res.append(('word', a))
    return res
for t in sys.argv[1:]:
    print(t, xrefs(int(t, 16)))
