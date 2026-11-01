#!/bin/bash
# mkrd.sh DEST SRC_ANNEX : builds a run dir (L.py, run/, crun/, tools/, results/, out/) from an annex tree
D=$1; X=$2
rm -rf "$D"; mkdir -p "$D/out" "$D/results"
cp "$X/e20-h3cd-disc/reader/L.py" "$D/L.py"
cp -r "$X/e20-h3/bin/run" "$D/run"
cp -r "$X/e20-h3/critic/run" "$D/crun"
cp -r "$X/e20-h3/bin/tools" "$D/tools"
cp -r "$X/e20-h3/critic/results/." "$D/results/"
cp -r "$X/e20-h3/bin/results/." "$D/results/" 2>/dev/null
cp "$X"/e20-h3cd-disc/reader/scripts/*.py "$D/run/"
cp "$X"/e20-h3cd-disc/critic/scripts/*.py "$D/crun/"
cp "$X/e20-h3c/t0/oracle/h3c_p2.py" "$D/run/"
cp "$X/e20-h3d/t0/oracle/h3d_m144.py" "$D/run/"
cp "$X"/e20-h3d/t0/oracle/my_*.py "$D/crun/"
cp "$X"/e20-a362-disc/critic/src/*.py "$D/crun/"
cp "$X/e20-a362-disc/critic/run/runpy.py" "$D/crun/"
cp "$X"/e20-h3b/scripts/*.py "$D/crun/"
cp "$X"/e20-h3b/scripts/pf_run.py "$D/run/"
