import re,sys
key={}
for l in open(sys.argv[1]).read().split('\n'):
    m=re.match(r'\s*t\s*(\d+) .* H .* z=(-?\d+) .*\| P ta=\d+ z=(-?\d+)',l)
    if m: key[int(m.group(1))]=(int(m.group(2)),int(m.group(3)))
dl={}
for l in open(sys.argv[2]).read().split('\n'):
    m=re.match(r't(\d+) heroZraw=(-?\d+) potZraw=(-?\d+)',l)
    if m: dl[int(m.group(1))]=(int(m.group(2)),int(m.group(3)))
from collections import Counter
ch=Counter(); cp=Counter()
for t in key:
    ch[key[t][0]-dl[t][0]]+=1; cp[key[t][1]-dl[t][1]]+=1
print('ticks',len(key),len(dl),'| hero z raw (key - DLL):',dict(ch),'| pot z raw (key - DLL):',dict(cp))
