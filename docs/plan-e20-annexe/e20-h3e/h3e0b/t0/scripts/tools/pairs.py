import os
P='D:/development/repo/alundra-casaengine-project-converter/docs/plan-e20-annexe/'
H='C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/h3e0b-t0/'
def walk(base):
    out=[]
    for r,d,f in os.walk(base):
        for x in f:
            p=os.path.join(r,x).replace(chr(92),'/')
            out.append(p[len(base):].lstrip('/'))
    return sorted(out)
def pairs():
    L=[]
    # m10
    for f in walk(H+'keys/m10_A/'):
        if f=='MANIFEST.md5': continue
        L.append(('m10',f,P+'e20-h3e/r2-m10/keys/A/'+f,H+'keys/m10_A/'+f))
    # m10 extra
    ex={'block_first_ticks_A.txt':P+'e20-h3e/r2-m10/keys/extraA/block_first_ticks.txt',
        'reload_nopick_reload_A.txt':P+'e20-h3e/r2-main/reload_nopick_reload_A.txt',
        'reload_nopick_noreload_A.txt':P+'e20-h3e/r2-main/reload_nopick_noreload_A.txt',
        'arc_rock_combined_A.txt':P+'e20-h3e/r2-main/arc_rock_combined_A.txt',
        'reload_nopick_reload_phase2_A.tsv':P+'e20-h3e/h3e1/t0/replay/keys/reload_nopick_reload_phase2.tsv',
        'reload_nopick_reload_tsv_stdout_A.txt':P+'e20-h3e/h3e1/t0/replay/keys/reload_nopick_reload_tsv_stdout.txt'}
    for k,o in ex.items(): L.append(('m10x',k,o,H+'keys/m10-extra/'+k))
    # m14
    for f in walk(H+'keys/m14_A/'):
        if f=='MANIFEST.md5': continue
        parts=f.split('/')
        if len(parts)==2: old=parts[0]+'_A/'+parts[1]
        else:
            b,ext=os.path.splitext(f); old=b+'_A'+ext
        oldp=P+'e20-h3e/r2-m14/out/'+old
        if not os.path.exists(oldp): oldp=P+'e20-h3e/r2-m14/out/'+f
        L.append(('m14',f,oldp,H+'keys/m14_A/'+f))
    # m14 critic
    for f in walk(H+'keys/m14-critic/'):
        if not ('_A' in f.split('/')[0] or '_A.' in f): continue
        L.append(('m14c',f,P+'e20-h3e/r2-m14-critic/out/'+f,H+'keys/m14-critic/'+f))
    # h3b
    for f in walk(H+'keys/h3b_A/'):
        if f.startswith('circle262') or f.startswith('check_sparks'): continue
        old=H+'keys/h3b_plain/'+f
        L.append(('h3b',f,old,H+'keys/h3b_A/'+f))
    for f in walk(H+'keys/h3c_A/'): L.append(('h3c',f,H+'keys/h3c_plain/'+f,H+'keys/h3c_A/'+f))
    for f in walk(H+'keys/h3d_A/'): L.append(('h3d',f,P+'e20-h3d/t0/replay/run1/out/'+f,H+'keys/h3d_A/'+f))
    return L
def rd(p):
    return open(p,encoding='utf-8',errors='replace',newline='').read().replace('\r','') if os.path.exists(p) else None
if __name__=='__main__':
    import collections
    st=collections.Counter(); 
    for fam,f,o,n in pairs():
        a,b=rd(o),rd(n)
        if a is None: st[(fam,'NOOLD')]+=1; print('NOOLD',fam,f); continue
        st[(fam,'same' if a==b else 'diff')]+=1
    for k,v in sorted(st.items()): print(k,v)
