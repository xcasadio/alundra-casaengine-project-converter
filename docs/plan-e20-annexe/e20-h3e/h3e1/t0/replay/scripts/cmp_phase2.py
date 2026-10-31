import sys
a = open(sys.argv[1]).read().split('\n')
b = open(sys.argv[2]).read().split('\n')
a = [l for l in a[2:] if l.strip()]
b = [l for l in b[2:] if l.strip()]
n = min(len(a), len(b))
print('rows phase 2: %d, rows of the key: %d, compared: %d' % (len(a), len(b), n))
bad = 0
for i in range(n):
    if a[i] != b[i]:
        xs, ys = a[i].split('\t'), b[i].split('\t')
        d = [(j, xs[j], ys[j]) for j in range(len(xs)) if xs[j] != ys[j]]
        bad += 1
        if bad <= 15:
            print('t', i + 1, 'line', i + 3, d)
print('differing rows:', bad)
