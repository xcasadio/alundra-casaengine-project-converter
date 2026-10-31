"""instrument_vec.py - E20.h4f1 T0 (a): patches a COPY of vec_water1.py so that it also dumps, for every driver case (the vector id), the status, the type and the word +0x290 poked in the cells 1..63 by prep_entities. The patched script makes the same vectors (verified by MD5 against disc/vec/). Never run on the filed file.
usage: python -I instrument_vec.py COPY_OF_vec_water1.py"""
import sys
p = sys.argv[1]
s = open(p, encoding='utf-8').read()
a = "def prep_entities(m, R, count, kinds=KINDS, status=(2, 2, 2, 3, 3, 4, 1, 0), w290=True):\n"
assert a in s
s = s.replace(a, "PREP = []\n\n\n" + a.replace("):\n", "):\n    r = _prep_entities(m, R, count, kinds, status, w290)\n    PREP.append([[i, m.peek(ent(i) + 0x10), m.peek(ent(i) + 0x68), m.peek(ent(i) + 0x290)] for i in range(1, 64)])\n    return r\n\n\ndef _prep_entities(m, R, count, kinds=KINDS, status=(2, 2, 2, 3, 3, 4, 1, 0), w290=True):\n"), 1)
b = "    vecs, errs, m = gen_driver(R, 2500)\n"
assert b in s
s = s.replace(b, b + "    json.dump(PREP[:len(vecs)], open(os.path.join(OUT, 'prep_driver.json'), 'w'))\n", 1)
open(p, 'w', encoding='utf-8').write(s)
