import json, glob, os
rows=[]
for f in sorted(glob.glob('out/*.json')):
    r=json.load(open(f,encoding='utf-8'))
    if r['id']=='baseline': continue
    k=r['killer']
    hit = None if k is None else any(k in x for x in r['failed'])
    rows.append((r['id'],r['family'],r['status'],len(r['failed']),k,hit))
for r in rows:
    if r[2]!='killed' or r[5] is False: print(r)
print(len(rows),'mutants;',sum(1 for r in rows if r[2]=='killed'),'killed;',sum(1 for r in rows if r[2]=='survived'),'survived;',sum(1 for r in rows if r[5]),'killed by the named killer;',sum(1 for r in rows if r[2]=='killed' and r[5] is False),'killed but not by the named killer')
