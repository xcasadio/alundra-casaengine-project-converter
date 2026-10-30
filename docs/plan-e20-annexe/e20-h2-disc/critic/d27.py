import sys
sys.path.insert(0, '.')
from lib import *
pr(0x80037730, 0x80037860)
print('callers of 80037730:',[ '%08x(in %08x)'%(c,func_of(c)) for c in callers(0x80037730)])
