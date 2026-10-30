"""manifest.py <rel dir> <out file>: SHA-1 of every file of the replay (outputs and stdout logs, not the oracle/ copy), sorted by relative name."""
import hashlib
import os
import sys

root, out = sys.argv[1], sys.argv[2]
rows = []
for dp, dn, fn in os.walk(root):
    if os.path.relpath(dp, root).split(os.sep)[0] in ('oracle', 'one-out'):
        dn[:] = []
        continue
    for f in fn:
        p = os.path.join(dp, f)
        rel = os.path.relpath(p, root).replace(os.sep, '/')
        rows.append('%s  %s' % (hashlib.sha1(open(p, 'rb').read()).hexdigest(), rel))
rows.sort(key=lambda r: r.split('  ', 1)[1])
open(out, 'w', newline='\n').write('\n'.join(rows) + '\n')
print(len(rows), 'files')
