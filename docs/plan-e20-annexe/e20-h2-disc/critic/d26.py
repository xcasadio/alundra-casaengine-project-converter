import sys
sys.path.insert(0, '.')
from lib import *
for c in (0x80030814,0x80033ed4,0x80052e38,0x80057ab0,0x800308d8,0x80033d84,0x8004e110,0x800540a0,0x80056058,0x800578d8):
    print('=====',hex(c))
    pr(c-0x24, c+4)
