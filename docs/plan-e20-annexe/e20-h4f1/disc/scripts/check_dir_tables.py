import re, sys
sys.path.insert(0, 'w/tools')
import exelib as E
src = open('head/AnimationTables.cs', encoding='utf-8').read()
def arr(name):
    m = re.search(r'public static readonly short\[\] %s =\s*\{(.*?)\};' % name, src, re.S)
    body = m.group(1)
    vals = []
    for tok in re.findall(r'unchecked\(\(short\)(0x[0-9a-fA-F]+)\)|(0x[0-9a-fA-F]+)', body):
        t = tok[0] or tok[1]
        v = int(t, 16)
        if tok[0] and v >= 0x8000: v -= 0x10000
        vals.append(v)
    return vals
x = arr('OffsetXList'); y = arr('OffsetYList')
ex = [E.s16(0x80023654 + 2*i) for i in range(32)]
ey = [E.s16(0x80023694 + 2*i) for i in range(32)]
print('DLL OffsetXList == exe 0x80023654:', x == ex, len(x))
print('DLL OffsetYList == exe 0x80023694:', y == ey, len(y))
