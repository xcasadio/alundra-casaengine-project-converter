import sys,re
for p in sys.argv[1:]:
    t=open(p,encoding="utf-8",newline="").read()
    nl="\r\n" if "\r\n" in t else "\n"
    pat=re.compile(r"^( +)(m\.zero\(W\.ent\(i\), 0x294\))([^\r\n]*)", re.M)
    assert len(pat.findall(t))==1,p
    def rep(mo):
        ind=mo.group(1)
        return mo.group(0)+nl+ind+"m.poke(W.ent(i), i)"+nl+ind+"m.poke(W.ent(i) + 0x48, 0xFFFFFFFF)"
    open(p,"w",encoding="utf-8",newline="").write(pat.sub(rep,t))
    print("patched",p)
