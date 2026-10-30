import sys
sys.path.insert(0, r'C:\Users\casad\scratch_dummy') if False else None
exec(open('bx.py').read().split("if __name__")[0])
base=0x80022D3C
for s in range(0x00,0x50):
    print("%02x -> %08x" % (s, u32(base+4*s)))
