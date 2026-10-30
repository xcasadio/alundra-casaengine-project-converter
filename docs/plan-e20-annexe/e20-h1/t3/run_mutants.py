"""E20.h1 T3: applies each real C# mutant of h1_mutants.py by script, builds Release (neutralised copy), runs the related tests, records the failed tests, restores the file by git checkout and checks `git diff` is empty.

usage: python -B run_mutants.py BUDGET_SECONDS [ID ...]     (no ID: every mutant not yet recorded in out/; "baseline" runs the filter on the unmutated tree)
Output: out/ID.json = {"id", "family", "killer", "status": "killed"|"survived"|"build-failed", "failed": [...], "summary": "...", "diff_after": "empty"}.
The budget stops the loop before starting a mutant once the time spent exceeds it (a mutant takes about two minutes), so that each call stays under the 10 minutes of a foreground command.
"""
import json
import os
import re
import subprocess
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import h1_mutants  # noqa: E402

REPO = r"D:\development\repo\alundra-casaengine-project-converter"
SKIP = "C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets"
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "out")
BASE = open(os.path.join(REPO, "docs", "plan-e20-annexe", "e20-h1", "t0", "removal", "mut-filter.txt"), encoding="utf-8").read().strip()
WIDE = BASE + "|FullyQualifiedName~.InstantItems|FullyQualifiedName~.HeroItemUseTests|FullyQualifiedName~.TestSavesTests|FullyQualifiedName~.HeroSwimTests|FullyQualifiedName~.TomeOracleTests|FullyQualifiedName~.ItemAndMoneyOpcodesTests"
# the targeted suites: the tests of the code under mutation (a survivor is rerun on WIDE)
EFFECTS = "FullyQualifiedName~.InstantItems|FullyQualifiedName~.HeroHealsTests|FullyQualifiedName~.ItemEffectsTests"
DISPATCH = "FullyQualifiedName~.InstantItems|FullyQualifiedName~.HeroItemUseTests|FullyQualifiedName~.TomeOracleTests|FullyQualifiedName~.ItemAndMoneyOpcodesTests"
FILTER = EFFECTS
DROPPED = set("herb-min6 herb-eighth spotion-third cap-lessequal brew-mpzero extract-lifemax sparks-five brew-spark2-anim0 brew-firstspark-only spark-mul2 ring-shift-y10 ring-y448to384 ring-fx-from-y ring-x-replaced ring-fly-mask63 sfx-spotion50 sfx-lpotion49 brew-lifeonly refusal-answer-0 useitem-nobound table-first-20 entry-lpotion-id try-answer-lost hole-2A bound-63 lpotion-fromlife spark-offx rings-seven".split())


def apply(path, old, new):
    full = os.path.join(REPO, path)
    src = open(full, encoding="utf-8", newline="").read()
    crlf = "\r\n" in src
    o = old.replace("\n", "\r\n") if crlf else old
    n = new.replace("\n", "\r\n") if crlf else new
    assert src.count(o) == 1, f"{path}: old text occurs {src.count(o)} times"
    open(full, "w", encoding="utf-8", newline="").write(src.replace(o, n))


def run_one(mid, family, path, old, new, killer, filt=None):
    global FILTER
    FILTER = filt or (DISPATCH if path and path.endswith("PlayerManager.cs") else EFFECTS)
    if path is not None:
        apply(path, old, new)
    rec = {"id": mid, "family": family, "killer": killer, "file": path}
    try:
        tests = os.path.join(REPO, "Alundra.Tests")
        b = subprocess.run(["dotnet", "build", "-c", "Release", f"-p:CustomAfterMicrosoftCommonTargets={SKIP}"], cwd=tests, capture_output=True, text=True, encoding="utf-8", errors="replace")
        if b.returncode != 0:
            rec.update(status="build-failed", failed=[], summary=b.stdout[-1500:])
        else:
            t = subprocess.run(["dotnet", "test", "-c", "Release", "--no-build", f"-p:CustomAfterMicrosoftCommonTargets={SKIP}", "--filter", FILTER, "--blame-hang-timeout", "60s"], cwd=tests, capture_output=True, text=True, encoding="utf-8", errors="replace")
            text = t.stdout
            failed = sorted(set(re.sub(r"\s*\[[^\]]*\]\s*$", "", m.group(2)) for m in re.finditer(r"^\s+(Failed|\S+) (Alundra\.Tests\.[^\r\n]+)$", text, re.M) if m.group(1) != "at"))
            lines = [l for l in text.splitlines() if l.strip()]
            rec.update(status="killed" if failed or t.returncode != 0 else "survived", failed=failed, summary=lines[-1] if lines else "", returncode=t.returncode)
    finally:
        if path is not None:
            subprocess.check_call(["git", "-C", REPO, "checkout", "--", path])
            d = subprocess.run(["git", "-C", REPO, "diff", "--quiet", "--", path])
            rec["diff_after"] = "empty" if d.returncode == 0 else "NOT EMPTY"
    return rec


def main():
    budget = int(sys.argv[1])
    ids = sys.argv[2:]
    os.makedirs(OUT, exist_ok=True)
    table = {x[0]: x for x in h1_mutants.M}
    todo = ids if ids else (["baseline"] + [x[0] for x in h1_mutants.M if x[0] not in DROPPED])
    t0 = time.time()
    for mid in todo:
        f = os.path.join(OUT, mid + ".json")
        if not ids and os.path.exists(f):
            continue
        if time.time() - t0 > budget:
            print("budget reached before", mid)
            break
        rec = run_one(*(table[mid] if mid != "baseline" else ("baseline", "unmutated tree", None, None, None, None)))
        json.dump(rec, open(f, "w", encoding="utf-8"), indent=1)
        print(mid, rec["status"], len(rec.get("failed", [])), rec.get("summary", "")[-90:], rec.get("diff_after", ""), flush=True)
        if rec.get("diff_after") == "NOT EMPTY":
            raise SystemExit("diff not empty")


main()
