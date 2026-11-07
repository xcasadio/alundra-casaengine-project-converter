"""For each cue sheet given, list every FILE it references and whether it exists, with its size. Read-only."""
import os
import re
import sys

for cue in sys.argv[1:]:
    folder = os.path.dirname(cue)
    print(f"== {cue}")
    with open(cue, "r", encoding="latin-1") as f:
        for line in f:
            m = re.match(r'\s*FILE\s+"([^"]+)"', line, re.IGNORECASE)
            if m:
                path = os.path.join(folder, m.group(1))
                if os.path.exists(path):
                    size = os.path.getsize(path)
                    print(f"   OK   {m.group(1)}  {size}  %2352={size % 2352}")
                else:
                    print(f"   MISSING {m.group(1)}")
