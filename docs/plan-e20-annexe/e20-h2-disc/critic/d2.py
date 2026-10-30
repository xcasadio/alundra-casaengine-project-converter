import sys
sys.path.insert(0, '.')
from lib import *
pr(0x80035260, 0x800352D0)
print('---- envelope')
pr(0x8003634C, 0x800363C0)
print('---- cancel default')
pr(0x800351A0, 0x800351D0)
print('---- cancel 800350c0')
pr(0x800350C0, 0x80035110)
