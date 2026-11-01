"""txtclass.py OLD NEW : align the lines of two tick-stamped keys on their body (tick tags masked) and report the shifts and the residual hunks."""
import re, sys, difflib
TICK=re.compile(r'^(t\s*)(\d+)')
def parse(path):
    out=[]
    for l in open(path,encoding='utf-8',errors='replace').read().replace('\r','').split('\n'):
        if not l.strip(): continue
        m=TICK.match(l)
        if m: out.append((int(m.group(2)), l[m.end():].strip()))
        else: out.append((None,l.strip()))
    return out
def body_mask(b):
    # mask ticks inside tuples (187, 'sound'...) and other tick words
    b=re.sub(r"\((\d+), '(sound|effect_[0-9A-Fa-f]+)'", r"(@, '\2'", b)
    return b
def run(old,new):
    o=parse(old); n=parse(new)
    ob=[body_mask(b) for t,b in o]; nb=[body_mask(b) for t,b in n]
    sm=difflib.SequenceMatcher(None,ob,nb,autojunk=False)
    shifts={}
    hunks=[]
    for tag,i1,i2,j1,j2 in sm.get_opcodes():
        if tag=='equal':
            for k in range(i2-i1):
                to=o[i1+k][0]; tn=n[j1+k][0]
                d=None if to is None or tn is None else tn-to
                shifts[d]=shifts.get(d,0)+1
        else:
            hunks.append((o[i1:i2],n[j1:j2]))
    return shifts,hunks
if __name__=='__main__':
    sh,hu=run(sys.argv[1],sys.argv[2])
    print('shifts',sh,'hunks',len(hu))
    for a,b in hu:
        print('--- old'); [print('  ',x[0],x[1][:150]) for x in a]
        print('+++ new'); [print('  ',x[0],x[1][:150]) for x in b]
