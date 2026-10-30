import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from my_units import *
def pilot(state, ground, slope, item=0x20):
    w = fresh(); w.m.ww(ITEM, item); w.put(0, hero(state=state, ground=ground, slope=slope))
    r = w.call(PILOT)
    return r, w.m.rw(ITEM), w.get(0).u32(0x88)
for st in (0x1F, 0x20, 0x21, 0x22, 0x23, 0x24, 0x25):
    print('state %02x ground slope3 ->' % st, pilot(st, 1, 3))
print('slope0 state22', pilot(0x22, 1, 0))
print('slope4 state22 (deep water)', pilot(0x22, 1, 4))
print('no ground state22', pilot(0x22, 0, 3))
# Envelope 0x8003634C: counter and release
ENV = 0x8003634C
def env(state, ground, slope, counter=5):
    w = fresh(); w.m.ww(ITEM, 0x20); w.m.ww(0x8012715C, counter); w.put(0, hero(state=state, ground=ground, slope=slope))
    w.call(ENV)
    return w.m.rw(ITEM), w.m.rw(0x8012715C)
print('env state 22 ->(item, counter)', env(0x22,1,3))
print('env state 25 ->', env(0x25,1,3))
print('env state 22 no ground ->', env(0x22,0,3))
print('env counter saturation', env(0x22,1,3,counter=0x7FFFFFFF))
