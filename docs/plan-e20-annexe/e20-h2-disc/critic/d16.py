import sys
sys.path.insert(0, '.')
from lib import *
from collections import defaultdict
m=defaultdict(list)
for s in range(0x50):
    m[u32(0x80022D3C+4*s)].append(s)
for k,v in m.items():
    if k in (0x80032680,0x8003251c,0x800324b8): print('%08x'%k, ['%02x'%x for x in v])
