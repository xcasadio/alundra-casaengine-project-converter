import json,glob,os,re
fams={}
for f in glob.glob('keys/wind2_*_dec_pf.json'):
    fam=re.sub(r'^wind2_|_dec_pf\.json$','',os.path.basename(f))
    g=f.replace('_dec_pf','_fix_pf')
    if not os.path.exists(g): continue
    a=json.load(open(f)); b=json.load(open(g))
    ra=a['rows']; rb=b['rows']
    diff=[x['t'] for x,y in zip(ra,rb) if {k:v for k,v in x.items()}!={k:v for k,v in y.items()}]
    fams[fam]=(len(diff), diff[:1])
for k,v in sorted(fams.items()): print('%-24s differing ticks: %3d first=%s'%(k,v[0],v[1]))
