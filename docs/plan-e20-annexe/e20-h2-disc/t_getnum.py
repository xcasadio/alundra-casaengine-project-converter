import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import scan
GN = 0x8004E428
print("GetNumberOfItem call sites:")
for a in scan.callsites(GN):
    ca = scan.const_args(a)
    f = scan.func_of(a)
    print("  %08x in %08x  args=%s" % (a, f if f else 0, ca))
