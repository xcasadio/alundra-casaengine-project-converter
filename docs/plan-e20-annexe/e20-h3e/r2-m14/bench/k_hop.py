"""k_hop.py - h3e reading, arc 1b: the hop of the child of the secret rock (opcodes 0x5B 'Turn entity with anim' [137, 1, 96] then 0x5E 'Set forceZ' [137, 0, 32], then 0x8D waits for PosZ <= terrain + 1).
0x5E (Script_94_05E @ 0x8003F1A0, read here): ForceZ (+0xB8) = (sra 8) of (((v2 | v3 << 8) << 16)) = (v2 | v3 << 8) * 256 for every entity of the search; here [0, 32] -> 0x2000 -> 0x200000 (32.0 px per tick).
The child is the global sprite 100 (the pickup of the item 0x46, 5 gilders) born by the REAL SpawnWarpEntity on the flat field; the harness writes ForceZ and the animation like the two opcodes would and counts the ticks until
PosZ <= terrain + 1 (the test of 0x8D @ 0x800404A8: read below).  The pickup's own A255 / C255 are the real ones.  usage: python -B k_hop.py [SPRITE] [FORCEZ_RAW]"""
import sys
import h3_game as G
from h3_game import *
sprite = int(sys.argv[1]) if len(sys.argv) > 1 else 100
force = int(sys.argv[2], 0) if len(sys.argv) > 2 else 0x200000
m, STATS = G.make(None, hero_px=(100, 100), indices=(1, 2, sprite))
e = G.spawn_global(m, sprite, 300, 300)
assert e
pad = W.Pad()
for t in range(1, 4):
    m.tick_no = t
    W.tick(m, pad, 0, check_pad=False)
print('child slot %#x type %d status %d  z %.4f forceZ %d anim %d  +0x274=%d' % (e, m.peeks(e + 0x68), m.peeks(e + 0x10), m.peeks(e + 0x11C) / 65536, m.peeks(e + 0xB8), m.peeks(e + 0x88), m.peeks(e + 0x274)))
m.poke(e + 0xB8, force)                      # 0x5E
m.poke(e + 0x88, 1)                          # 0x5B [137, 1, 96]: the animation 1 (the direction byte 96 is not used here)
airborne = None
for k in range(1, 400):
    m.tick_no = 3 + k
    W.tick(m, pad, 0, check_pad=False)
    z = m.peeks(e + 0x11C)
    ground = m.peeks(e + 0x144)
    if True:
        print('k+%3d z %.3f px forceZ %d onground %d' % (k, z / 65536, m.peeks(e + 0xB8), ground))
    if k > 2 and ground:
        print('landed at k+%d (IsOnGround), z %.3f' % (k, z / 65536))
        break
