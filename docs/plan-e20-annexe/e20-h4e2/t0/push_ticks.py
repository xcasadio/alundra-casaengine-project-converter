"""T0 (a): per key, the number of ticks where C65 writes a push (non-empty 'push' column) and the first/last such tick. usage: python -B push_ticks.py KEYDIR"""
import json, os, sys
d = sys.argv[1]
tot = 0
for f in sorted(os.listdir(d)):
    if not f.endswith('.json'):
        continue
    k = json.load(open(os.path.join(d, f)))
    ts = [r['t'] for r in k['rows'] if r['push']]
    tot += len(ts)
    print('%-44s ticks_with_push=%3d first=%s last=%s' % (f[:-5], len(ts), ts[0] if ts else '-', ts[-1] if ts else '-'))
print('keys', len(os.listdir(d)), 'keys with a push', sum(1 for f in os.listdir(d) if any(r['push'] for r in json.load(open(os.path.join(d, f)))['rows'])), 'total ticks', tot)
