"""my_potwalk_nowake.py - E20.h3d T0, the script of the critic (my_potwalk.py) WITHOUT the Circle at t1 and the Square at t42: no bean is thrown, the pot stays dormant. Original docstring: critic (2026-10-27): the hero WALKS to a REAL magic pot (woken by a thrown bean) and JUMPS ONTO it from the ground, waits on it, then jumps from it.
Own code on the copied oracle (Machine, World, spellworld.make, scen_beans.make_world); no poke of the hero's position after the start.
Usage: python -I L.py run my_potwalk.py <walk_start> <jump_tick> <wait_jump_tick> [nticks] [dirmask]
  walk_start : tick at which RIGHT is first held
  jump_tick  : tick at which CROSS is pressed (RIGHT still held) to jump onto the pot
  wait_jump  : tick at which CROSS is pressed again, hero standing on the pot (no direction)
"""
import sys
import world as W
import scen_beans as B
from scen_lib import *

HERO0 = W.ent(0)
ZF = 0xB8
GROUND = 0x144
SUP = 0x12C
POSX, POSY, POSZ = 0x114, 0x118, 0x11C


def pk(m, a):
    return m.peeks(a)


def hero_line(m):
    h = HERO0
    return 'H ta=%#x x=%.3f y=%.3f z=%.4f fz=%d gnd=%d sup=%#x' % (pk(m, h + 0x88), pk(m, h + POSX) / 65536, pk(m, h + POSY) / 65536, pk(m, h + POSZ) / 65536, pk(m, h + ZF), pk(m, h + GROUND), m.peek(h + SUP))


def pot_line(m, pot):
    return 'P ta=%d z=%.4f fz=%d cnt=%d' % (pk(m, pot + 0x88), pk(m, pot + POSZ) / 65536, pk(m, pot + ZF), pk(m, pot + 0x1C))


def go(walk_start, jump_tick, wait_jump, nticks, release=None, px=134.5, py=100.0, first=95):
    m, STATS, pot = B.make_world(True, px, py)
    pad = W.Pad()
    prev = None
    print('=== walk_start', walk_start, 'jump_tick', jump_tick, 'wait_jump', wait_jump, 'pot', hex(pot), 'pot x', px)
    for t in range(1, nticks + 1):
        m.tick_no = t
        hold = 0
        if walk_start <= t <= (release if release is not None else jump_tick + 25) and t < wait_jump:
            hold |= W.RIGHT
        if t == jump_tick:
            hold |= W.CROSS
        if t == wait_jump:
            hold |= W.CROSS
        j0 = len(m.journal)
        W.tick(m, pad, hold, check_pad=False)
        line = (hero_line(m), pot_line(m, pot))
        jr = [(x[1], x[2] if x[1] == 'sound' else x[2][:2]) for x in m.journal[j0:] if x[1] not in ('pass_38E84_effects_stub',)]
        key = (line, tuple(jr))
        if key != prev and t >= first:
            print(' t%3d hold=%#06x %s | %s %s' % (t, hold, line[0], line[1], jr if jr else ''))
        prev = key


if __name__ == '__main__':
    a = [int(x) for x in sys.argv[1:]]
    walk_start, jump_tick, wait_jump = a[0], a[1], a[2]
    nticks = a[3] if len(a) > 3 else 260
    release = a[4] if len(a) > 4 else None
    go(walk_start, jump_tick, wait_jump, nticks, release)
