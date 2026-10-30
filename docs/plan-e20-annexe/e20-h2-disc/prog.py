"""Pretty-print an event program range: python -I prog.py MAP TABLE IDX [pc_from pc_to]"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus


def dump(mid, table, idx, lo=None, hi=None, out=sys.stdout):
    d = corpus.load_map(mid)
    for t, i, s, e, codes in corpus.programs(mid, d):
        if t == table and i == idx:
            out.write("map %d %s[%d] start=%d end=%d\n" % (mid, t, i, s, e))
            for pc, op, ops in corpus.decode(codes, s, e):
                if lo is not None and pc < lo:
                    continue
                if hi is not None and pc > hi:
                    break
                nm = corpus.SIZES[op][1]
                out.write("  %5d  %02X %-45s %s\n" % (pc, op, nm, list(ops)))
            return
    out.write("program not found\n")


if __name__ == '__main__':
    mid = int(sys.argv[1]); table = sys.argv[2]; idx = int(sys.argv[3])
    lo = int(sys.argv[4]) if len(sys.argv) > 4 else None
    hi = int(sys.argv[5]) if len(sys.argv) > 5 else None
    dump(mid, table, idx, lo, hi)
