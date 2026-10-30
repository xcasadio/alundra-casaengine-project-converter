import sys, functools
import m10run
from m10run import *
m10run.build = functools.partial(m10run.build, indices=(1, 2, 25, 100, 247, 254))
R = Run(156, 440, 'right', flags=(215, 712), events=True, spawn_block=False)
m = R.m
spawned = []
for i, e in enumerate(R.md.entities):
    if not e: continue
    p = m.call(SPAWN_REC, 0, i, 0) & M32
    if p: spawned.append((i, (p - HERO) // 0x294))
    if i == 104: R.blk = p
print(spawned)
m.uninit_reads.clear()
for t in range(1, 70):
    row = R.step(pad_hold(t, 'right'))
    if t in (3, 4, 5, 6, 10, 30, 60):
        used = [(i, m.peeks(W.ent(i) + 0x68), m.peeks(W.ent(i) + 0x10)) for i in range(0, 20) if m.peeks(W.ent(i) + 0x10)]
        print('t', t, 'hero', row['hx'], row['hy'], 'anim', row['hanim'], 'bomb st', row['bst'], 'used slots (slot,type,status):', used)
