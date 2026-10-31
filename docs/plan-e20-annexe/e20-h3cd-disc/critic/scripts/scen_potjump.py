"""scen_potjump.py - h3c/h3d discovery (2026-10-27): the hero on a REAL magic pot (map sprite 153 record of map 12) woken by a thrown bean, then a jump from it.
Own code on the copied oracle (Machine, World, spellworld.make, scen_beans.make_world).  Prints per tick the hero (state, z, ForceZ, ground, +0x12C) and the pot (target/current animation, z, ForceZ).
Usage: python -I L.py critic_run scen_potjump.py [wake|control|nowake]
 wake    : bean thrown at the pot (as scen_beans.go), the pot wakes (t64..t86), the hero is put ON the pot at t90, waits, presses Cross.
 control : the same jump from the flat ground without any pot (the normal jump).
 nowake  : a dormant pot (never woken), the hero put on it, Cross.
"""
import sys
import spellworld as S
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
    return 'H ta=%#x ca=%#x z=%.4f fz=%d gnd=%d sup=%#x st=%d' % (pk(m, h + 0x88), pk(m, h + 0x90), pk(m, h + POSZ) / 65536, pk(m, h + ZF), pk(m, h + GROUND), m.peek(h + SUP), pk(m, h + 0x10))


def pot_line(m, pot):
    return 'P ta=%d ca=%d z=%.4f fz=%d (+274=%.4f) endflag=%d cnt=%d' % (pk(m, pot + 0x88), pk(m, pot + 0x90), pk(m, pot + POSZ) / 65536, pk(m, pot + ZF), pk(m, pot + 0x274) / 65536, pk(m, pot + 0xAC), pk(m, pot + 0x1C))


def go(mode, hold_cross_at, nticks, put_at=90, px=134.5, py=100.0):
    with_pot = mode != 'control'
    m, STATS, pot = B.make_world(with_pot, px, py)
    pad = W.Pad()
    seed_z = {}
    prev = None
    print('=== mode', mode, 'pot', pot and hex(pot), 'hero start x', pk(m, HERO0 + POSX) / 65536, 'y', pk(m, HERO0 + POSY) / 65536)
    for t in range(1, nticks + 1):
        m.tick_no = t
        hold = 0
        if mode == 'wake':
            if t == 1:
                hold = W.CIRCLE
            elif t == 42:
                hold = W.SQUARE
        if t == hold_cross_at:
            hold |= W.CROSS
        j0 = len(m.journal)
        # the hero is put on the pot (or, for the control, left where it is) between two ticks
        if t == put_at and pot:
            m.poke(HERO0 + POSX, m.peek(pot + POSX))
            m.poke(HERO0 + POSY, m.peek(pot + POSY))
            m.poke(HERO0 + POSZ, seed_z.get('raw', m.peek(pot + POSZ) + ((12 + 4) << 16) + 1))
            m.poke(HERO0 + ZF, 0)
            print('  -- t%d: hero put on the pot at raw z %#x' % (t, m.peek(HERO0 + POSZ)))
        W.tick(m, pad, hold, check_pad=False)
        if mode == 'wake' and t < put_at:
            for i in ents(m):
                e = W.ent(i)
                if m.peeks(e + 0x68) == 1 and m.peeks(e + 0x10) in (2, 3, 4):
                    seed_z['raw'] = m.peek(e + POSZ)
        line = (hero_line(m), pot_line(m, pot) if pot else '')
        jr = [(x[1], x[2] if x[1] == 'sound' else x[2][:2]) for x in m.journal[j0:] if x[1] not in ('pass_38E84_effects_stub',)]
        key = (line, tuple(jr))
        if key != prev and (t >= put_at - 2 or mode == 'control'):
            print(' t%3d %s | %s %s' % (t, line[0], line[1], jr if jr else ''))
        prev = key


if __name__ == '__main__':
    mode = sys.argv[1] if len(sys.argv) > 1 else 'wake'
    if mode == 'wake':
        go('wake', hold_cross_at=140, nticks=200)
    elif mode.startswith('early'):
        go('wake', hold_cross_at=int(mode[5:] or 100), nticks=int(mode[5:] or 100) + 45)
    elif mode == 'nowake':
        go('nowake', hold_cross_at=140, nticks=200, put_at=10)
    else:
        go('control', hold_cross_at=10, nticks=60)
