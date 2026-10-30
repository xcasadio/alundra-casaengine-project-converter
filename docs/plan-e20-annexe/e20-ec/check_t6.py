import sys, os, hashlib
E, m1, m2, root = sys.argv[1:5]
def load(p):
    d={}
    for l in open(p,encoding='utf-8'):
        l=l.rstrip('\n')
        if l: h,r=l.split('  ',1); d[r]=h
    return d
a=load(m1); b=load(m2)
changed=sorted(p for p in set(a)&set(b) if a[p]!=b[p]); added=set(b)-set(a); removed=set(a)-set(b)
rows=[l.rstrip('\r\n').split('\t') for l in open(E+'/predicted_export_changes.tsv',encoding='utf-8')]
assert rows[0]==['path','old_size','new_size','old_sha1','new_sha1']; rows=rows[1:]
print('added',len(added),'removed',len(removed),'changed',len(changed),'predicted rows',len(rows))
pred={r[0]:r for r in rows}
exp=set(pred)|{'report.json'}
print('changed == predicted + report.json:', set(changed)==exp)
bad_old=[p for p,r in pred.items() if a.get(p)!=r[3]]
bad_new=[p for p,r in pred.items() if b.get(p)!=r[4]]
bad_size=[p for p,r in pred.items() if os.path.getsize(os.path.join(root,p))!=int(r[2])]
print('old-sha mismatches',len(bad_old),'new-sha mismatches',len(bad_new),'new-size mismatches',len(bad_size))
print('size delta total', sum(int(r[2])-int(r[1]) for r in rows))
# manifest without report.json
text=''.join('%s  %s\n'%(h,p) for p,h in sorted(b.items()) if p!='report.json')
print('manifest sha1 without report.json:',hashlib.sha1(text.encode('utf-8')).hexdigest(),len(b)-1,'lines')
pm=open(E+'/predicted_manifest_without_report.txt','rb').read()
print('equals predicted file bytes:', pm==text.encode('utf-8'))
print('AssetInfos.json same in m1,m2:', [p for p in b if p.endswith('AssetInfos.json')], [a[p]==b[p] for p in b if p.endswith('AssetInfos.json')])
