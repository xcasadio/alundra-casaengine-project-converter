import sys, os
sys.path.insert(0, r'C:\Users\casad\AppData\Roaming\Python\Python314\site-packages')
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import h
from h import Ent, World, ENT0, STRIDE

ITEM = 0x80127164
COUNT = 0x80134360
START = 0x80034320
PILOT = 0x80035260
WALL = 0x80037488


def fresh():
    w = World()
    w.m.ww(ITEM, 0)
    w.m.ww(COUNT, 0)
    return w


def hero(**kw):
    e = Ent()
    e.set32(0x88, kw.get('state', 0))
    e.set32(0xE4, kw.get('e4', 0))
    e.set32(0xE8, kw.get('e8', 0))
    e.set32(0x144, kw.get('ground', 1))
    e.set32(0x18C, kw.get('slope', 3))
    e.set32(0x1D8, kw.get('x', 0))
    e.set32(0x1DC, kw.get('y', 0))
    e.set32(0x1E0, kw.get('z', 0))
    e.set32(0x1F0, kw.get('bx', 1376255))
    e.set32(0x1F4, kw.get('by', 983039))
    e.set32(0x1F8, kw.get('bz', 2097151))
    return e


def ent(**kw):
    e = Ent()
    e.set32(0x10, kw.get('status', 2))
    e.set32(0x20, kw.get('blocked', 0))
    e.set32(0x28, kw.get('f28', 0))
    e.set32(0x6C, kw.get('flags', 0x80))
    e.set32(0xB4, kw.get('animflags', 0))
    e.set32(0x1D8, kw.get('x', 0))
    e.set32(0x1DC, kw.get('y', 0))
    e.set32(0x1E0, kw.get('z', 0))
    e.set32(0x1F0, kw.get('bx', 100))
    e.set32(0x1F4, kw.get('by', 100))
    e.set32(0x1F8, kw.get('bz', 100))
    return e


def run_start(h_, ents=(), item=0, count=None):
    w = fresh()
    w.m.ww(ITEM, item)
    w.put(0, h_)
    for i, e in enumerate(ents):
        w.put(i + 1, e)
    w.m.ww(COUNT, len(ents) if count is None else count)
    w.j.clear()
    r = w.call(START, 0x20)
    st = w.get(0).u32(0x88)
    return r, st, [x for x in w.j if x[0] == 'sound']


if __name__ == '__main__':
    # ---- branch 1: slope x state
    ok = []
    for slope in range(8):
        for state in (0, 1, 2, 0x2B):
            r, st, snd = run_start(hero(slope=slope, state=state), item=0)
            if r == 0:
                ok.append((slope, state, st))
    print('B1 successes (slope,state,newstate):', ok)
    # direction / MP / carried etc. not tested: set +0x2C, +0x8C
    r, st, snd = run_start(hero(slope=3, state=0), item=0)
    print('B1 plain', r, hex(st), snd)
    # branch 2 plain success
    r, st, snd = run_start(hero(slope=3, state=0x22), item=0x20)
    print('B2 plain (no entities)', r, hex(st), snd)
    for slope in (0, 3, 4, 7):
        r, st, snd = run_start(hero(slope=slope, state=0x22), item=0x20)
        print('B2 slope', slope, r, hex(st))
    for state in (0x20, 0x21, 0x23, 0x24, 0, 1, 0x2B):
        r, st, snd = run_start(hero(slope=3, state=state), item=0x20)
        print('B2 state', hex(state), r, hex(st), snd)
    for e4, e8 in ((1, 0), (-1, 0), (0, 1), (0, -1), (0x10000, 0)):
        r, st, snd = run_start(hero(slope=3, state=0x22, e4=e4, e8=e8), item=0x20)
        print('B2 e4,e8', e4, e8, r, hex(st))
    r, st, snd = run_start(hero(slope=3, state=0x22, ground=0), item=0x20)
    print('B2 no ground', r, hex(st))
    # other item in progress (0x1F): the start fn itself for item 0x20 argument? it only reads [item]
    for it in (0x1F, 0x23, 0x21):
        r, st, snd = run_start(hero(slope=3, state=0x22), item=it)
        print('B2 item', hex(it), r, hex(st))
