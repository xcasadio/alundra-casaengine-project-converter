import sys
sys.path.insert(0, '.')
from lib import *
pr(0x80031974, 0x80031a68)
print('callers of 80031974:',[ '%08x(in %08x)'%(c,func_of(c)) for c in callers(0x80031974)])
