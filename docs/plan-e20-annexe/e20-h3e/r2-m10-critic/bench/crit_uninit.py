import functools
import m10run
from m10run import *
m10run.build = functools.partial(m10run.build, indices=(1, 2, 25, 100, 247, 254))
R = Run(156, 440, 'right', flags=(215, 712), events=True, spawn_block=False)
m = R.m
print('after build:', len(m.uninit_reads))
for i, e in enumerate(R.md.entities):
    if not e: continue
    n0 = len(m.uninit_reads)
    p = m.call(SPAWN_REC, 0, i, 0) & M32
    if len(m.uninit_reads) != n0:
        print('record', i, 'spawn read uninitialised words:', len(m.uninit_reads) - n0)
print('total uninit reads during the 14 load-time spawns:', len(m.uninit_reads))
if m.uninit_reads:
    try:
        print(sorted(m.uninit_reads)[:10] if not isinstance(m.uninit_reads, dict) else list(m.uninit_reads.items())[:10])
    except Exception as ex:
        print(ex)
