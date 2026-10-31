"""manifest.py <run dir> <out file>: SHA-1 of every output of the replay (out/ and results/), sorted by relative name; the copies of the oracle (run, crun, tools) and __pycache__ are not listed."""
import hashlib, os, sys
root, out = sys.argv[1], sys.argv[2]
rows = []
for top in ('out', 'results'):
    for dp, dn, fn in os.walk(os.path.join(root, top)):
        for f in fn:
            p = os.path.join(dp, f)
            rel = os.path.relpath(p, root).replace(os.sep, '/')
            rows.append('%s  %s' % (hashlib.sha1(open(p, 'rb').read()).hexdigest(), rel))
rows.sort(key=lambda r: r.split('  ', 1)[1])
open(out, 'w', newline='\n').write('\n'.join(rows) + '\n')
print(len(rows), 'files')
