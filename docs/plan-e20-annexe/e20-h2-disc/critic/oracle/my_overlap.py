import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from my_units import *
def exitok(ents, count=None, **hk):
    r, st, snd = run_start(hero(slope=3, state=0x22, **hk), ents, item=0x20, count=count)
    return r == 0
H = dict()
# X axis boundaries (y,z overlap at 0)
res = {}
for e in (-102, -101, -100, 0, 1376255, 1376256, 1376257):
    res[e] = not exitok([ent(x=e)])  # True = blocks
print('X: entity x -> blocks', res)
res = {}
for e in (-101, -100, 983038, 983039, 983040):
    res[e] = not exitok([ent(y=e)])
print('Y:', res)
res = {}
for e in (-101, -100, 2097150, 2097151, 2097152):
    res[e] = not exitok([ent(z=e)])
print('Z:', res)
# hero not at origin: asymmetry check: hero x=1000; ent at 1000-100 and 1000-101
print('hero x=1000, ent x=900 blocks?', not exitok([ent(x=900)], x=1000), 'ent x=899', not exitok([ent(x=899)], x=1000))
# filters
for st in (0,1,2,3,4,5):
    print('status', st, 'blocks' if not exitok([ent(status=st)]) else 'free')
print('+0x20 nonzero', 'blocks' if not exitok([ent(blocked=1)]) else 'free')
print('+0x28 nonzero', 'blocks' if not exitok([ent(f28=1)]) else 'free')
for fl in (0, 0x80, 0x100, 0x180, 0x7F):
    print('flags', hex(fl), 'blocks' if not exitok([ent(flags=fl)]) else 'free')
for af in (0, 0x10, 0x40, 0x80, 0xD0, 0x7F):
    print('animflags', hex(af), 'blocks' if not exitok([ent(animflags=af)]) else 'free')
# loop bounds: count semantics
blocker = ent()
free = ent(status=0)
print('count=1, blocker in slot1:', not exitok([blocker], count=1))
print('count=1, blocker in slot2:', not exitok([free, blocker], count=1))
print('count=2, blocker in slot2:', not exitok([free, blocker], count=2))
print('count=0, blocker in slot1:', not exitok([blocker], count=0))
print('count=-1, blocker in slot1:', not exitok([blocker], count=0xFFFFFFFF))
# does hero (slot 0) overlap with itself? (no entities) -> success shown earlier
