"""Who jumps to the aqua-cape give (map 439/17 B[22] pc 2433) : search 0x78 'Store choice param and jump' / 0x02 Goto / 0x03 / 0x04 with a relative target landing on 2408..2453, over all programs of the map.  Read-only."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus
def s16(lo, hi):
    v = lo | (hi << 8)
    return v - 0x10000 if v & 0x8000 else v
for mid in (439, 17):
    d = corpus.load_map(mid)
    for t, i, s, e, codes in corpus.programs(mid, d):
        for pc, op, ops in corpus.decode(codes, s, e):
            if op in (0x02, 0x03, 0x04) and len(ops) >= 2:
                tgt = pc + s16(ops[0], ops[1])
                if 2404 <= tgt <= 2456 and not (t == 'B' and i == 22 and 2404 <= pc <= 2456):
                    print("map %d %s[%d] pc=%d op=%02X ops=%s -> target %d" % (mid, t, i, pc, op, list(ops), tgt))
            if op == 0x78:
                tgt = pc + s16(ops[0], ops[1])
                if 2404 <= tgt <= 2460:
                    print("map %d %s[%d] pc=%d op=78 ops=%s -> target %d" % (mid, t, i, pc, list(ops), tgt))
    # Strings 34 and 36
    ss = d['Strings']
    print("map", mid, "str#34:", ss[34].replace('\n', ' ')[:120], "| str#36:", ss[36].replace('\n', ' ')[:120])
