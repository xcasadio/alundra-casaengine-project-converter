"""Count, per test method of the given classes, the cases of a .trx result file and how many of them wrote
"executed" to their output (the real-data tests return early, silently, when data-extracted/ or an annex is
missing; "executed" is their proof of having run). docs/plan-bgm-tick-pal.md, T0.3 and T3.1.
Usage: python -I trx_executed.py <results.trx> [ClassName ...]
"""
import collections
import sys
import xml.etree.ElementTree as ET

NS = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
trx = sys.argv[1]
classes = sys.argv[2:] or ["BgmLoopAtMarkerTests", "BgmFreshSoundSystemTests", "MusicPlayerTests"]
root = ET.parse(trx).getroot()
stats = collections.OrderedDict()
for r in root.iterfind(".//t:UnitTestResult", NS):
    name = r.get("testName")
    cls = next((c for c in classes if ("." + c + ".") in name), None)
    if cls is None:
        continue
    method = name.split("." + cls + ".", 1)[1].split("(", 1)[0]
    out = r.find("t:Output/t:StdOut", NS)
    executed = out is not None and out.text is not None and "executed" in out.text
    key = cls + "." + method
    s = stats.setdefault(key, {"cases": 0, "passed": 0, "executed": 0})
    s["cases"] += 1
    s["passed"] += r.get("outcome") == "Passed"
    s["executed"] += executed
for key in sorted(stats):
    s = stats[key]
    print("%-95s cases %3d  passed %3d  executed %3d" % (key, s["cases"], s["passed"], s["executed"]))
