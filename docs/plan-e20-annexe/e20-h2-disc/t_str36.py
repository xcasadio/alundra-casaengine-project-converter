import sys, os, re
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus
names = corpus.names()
# which maps carry the local string "Cape d'eau reçue." and where is it displayed (textId 0x80|idx)
for mid in corpus.map_ids():
    d = corpus.load_map(mid)
    ss = d.get('Strings') or []
    idxs = [k for k, s in enumerate(ss) if isinstance(s, str) and re.search(r"Cape d'eau", s)]
    if not idxs:
        continue
    for t, i, s, e, codes in corpus.programs(mid, d):
        for pc, op, ops in corpus.decode(codes, s, e):
            tid = None
            if op == 0x0D: tid = ops[0]
            elif op == 0x5C: tid = ops[1]
            elif op == 0xC4: tid = ops[3]
            if tid is not None and (tid & 0x80) and (tid & 0x7F) in idxs:
                print("map %d (%s) str#%s shown by %02X at %s[%d] pc=%d ops=%s" % (mid, names.get(mid), idxs, op, t, i, pc, list(ops)))
    print("   map %d decode: item ops 0x82 with 40: " % mid, [ (t,i,pc) for t,i,s,e,codes in corpus.programs(mid,d) for pc,op,ops in corpus.decode(codes,s,e) if op==0x82 and ops[0]==40])
