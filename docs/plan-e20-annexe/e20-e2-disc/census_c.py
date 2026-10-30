import json, glob, collections, os, re
root = r'D:/development/repo/alundra-casaengine-project-converter/data-extracted/data'
cnt = collections.Counter()
per = collections.defaultdict(list)
n = 0
files = [p for p in glob.glob(root + '/map_*.json') if re.search(r'map_(\d+)\.json$', p)]
for p in sorted(files, key=lambda s: int(re.search(r'map_(\d+)\.json$', s).group(1))):
    m = re.search(r'map_(\d+)\.json$', p)
    d = json.load(open(p, encoding='utf-8'))
    info = d['Info']
    n += 1
    cnt[info['C']] += 1
    per[info['C']].append(int(m.group(1)))
print('maps', n)
print('C (byte +0xA) histogram:', sorted(cnt.items()))
for c, lst in sorted(per.items()):
    print('C=%d: %d maps; first %s' % (c, len(lst), lst[:12]))
# the other related bytes
cnt2 = collections.Counter()
for p in glob.glob(root + '/map_*.json'):
    if not re.search(r'map_(\d+)\.json$', p):
        continue
    d = json.load(open(p, encoding='utf-8'))
    cnt2[(d['Info']['SlideEffectId'], d['Info']['BalanceLevel'])] += 1
print('(SlideEffectId, BalanceLevel):', sorted(cnt2.items()))
