"""Any entity: opcodes that set (0x1A, 0x59, 0x5B) or test (0xB7, 0xB8) an animation 32..36, with the search operand; counted by map.  Read-only."""
import sys, os, collections
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import corpus
res = collections.defaultdict(list)
for mid, t, i, pc, op, ops in corpus.all_ops():
    if op == 0x1A and 32 <= ops[0] <= 36: res[('1A', None, ops[0])].append((mid, t, i, pc))
    if op in (0x59, 0xB7, 0xB8) and 32 <= ops[1] <= 36: res[(hex(op), ops[0], ops[1])].append((mid, t, i, pc))
    if op == 0x5B and 32 <= ops[1] <= 36: res[('5B', ops[0], ops[1])].append((mid, t, i, pc))
for k in sorted(res, key=lambda x: str(x)):
    print(k, len(res[k]), sorted({s[0] for s in res[k]})[:12])
print("total keys", len(res))
