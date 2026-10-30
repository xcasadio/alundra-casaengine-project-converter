"""assembles vec_water2.py from the helper head / tail of vec_water1.py and the new generators (build helper, not an oracle)"""
import os
HERE = os.path.dirname(os.path.abspath(__file__))


def rd(n):
    return open(os.path.join(HERE, n), encoding='utf-8').read()


head, tail, mid, main = rd('_vec_water1_head.txt'), rd('_vec_water1_tail.txt'), rd('_vec_water2_mid.txt'), rd('_vec_water2_main.txt')
start = head.index('import json')
doc = '"""vec_water2.py - h4f2 discovery (read-only): replayable vectors (every data word READ and WRITTEN, format of e20-h4b/bin/vec/README.txt) of the water-2 side of the shared pilot (item 0x2E), recorded on the REAL MIPS code of\n' \
      'ALUN_CD.EXE (France) by the TM machine of e20-h4b/bin/h (the copy ../vech), and compared with MY OWN model (w2model.py, written from the listings, not w1model.py).  Derived from vec_water1.py (h4f1): the helpers (View, stubs, compare,\n' \
      'replay) are copied ; the generators are new (item 0x2E only, a wider grid, the effect-mask families, a different seed).\n\n' \
      '  driver  0x80035790   item 0x2E (guard 0x800351B8 and cancel 0x800350C0 -> 0x80034C54 -> DestroyEntityNoFx 0x8003A774, and the full heal 0x80033274, are the REAL code ; SpawnWarpEntity 0x80039F58, CreateEffectEntity 0x8003BDD8\n' \
      '                       and PlaySoundEffect 0x800490FC are journalling stubs)\n  cancel  0x80034C54   (called directly, with effect masks)\n  heal    0x80033274   (called directly)\n\n' \
      'usage: python -B vec_water2.py OUTDIR [seed]\nIt also replays EVERY vector file from an EMPTY memory and prints the model-versus-binary result and the coverage."""\n'
head2 = doc + head[start:]
head2 = head2.replace('import w1model as W', 'import w2model as W')
head2 = head2.replace('else 20261029', 'else 20261030')
head2 = head2.replace('EFFECT_RET = 0x801E8000', 'EFFECT_RET = 0x801E8000\nHEALCNT = W.HEALCNT', 1)
open(os.path.join(HERE, 'vec_water2.py'), 'w', encoding='utf-8').write(head2 + '\n' + mid + '\n' + tail + '\n\n' + main)
print('written')
