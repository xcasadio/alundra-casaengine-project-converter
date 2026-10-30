"""E20.h1 T2 removal proof: REAL mutation applied by script, built in Release (neutralised copy), the related tests run, the failed tests listed, the file restored by git checkout.

usage: python -B mutate.py ID
ID: stubs | useitem-24 | useitem-25 | useitem-26 | useitem-27 | useitem-29 | sfx-XX (same items) | noemit-BODY (Herb, LargePotion, SmallPotion, LargeCrystal, Brew, LargeHeart)
Output: out/ID.failed.txt (one failed test per line) and out/ID.summary.txt (the last line of the run).
"""
import os
import re
import subprocess
import sys

REPO = r"D:\development\repo\alundra-casaengine-project-converter"
SKIP = r"C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets"
OUT = os.path.join(REPO, "docs", "plan-e20-annexe", "e20-h1", "t2", "removal", "out")
FILTER = open(os.path.join(REPO, "docs", "plan-e20-annexe", "e20-h1", "t0", "removal", "mut-filter.txt"), encoding="utf-8").read().strip() + "|FullyQualifiedName~.InstantItems|FullyQualifiedName~.HeroItemUseTests|FullyQualifiedName~.TestSavesTests|FullyQualifiedName~.HeroSwimTests|FullyQualifiedName~.TomeOracleTests"


def edit(path, fn):
    src = open(path, encoding="utf-8", newline="").read()
    new = fn(src)
    assert new != src, "the mutation changed nothing"
    open(path, "w", encoding="utf-8", newline="").write(new)


def mutate(mid):
    pm = os.path.join(REPO, "Alundra", "Hero", "PlayerManager.cs")
    ii = os.path.join(REPO, "Alundra", "Hero", "InstantItems.cs")
    hh = os.path.join(REPO, "Alundra", "Hero", "HeroHeals.cs")
    if mid == "stubs":
        def f(s):
            m = re.search(r" item == HerbItem \? InstantItems\.StartHerb\(player, item\) : .*? item == SmallPotionItem \? InstantItems\.StartSmallPotion\(player, item\) :", s)
            assert m
            return s[:m.start()] + s[m.end():]
        edit(pm, f)
        return [pm]
    kind, _, arg = mid.partition("-")
    if kind == "useitem":
        edit(ii, lambda s: s.replace("        PlayerManager.UseItem(state, unchecked((int)item));", f"        if (item != 0x{arg}) {{ PlayerManager.UseItem(state, unchecked((int)item)); }}", 1))
        return [ii]
    if kind == "sfx":
        edit(ii, lambda s: s.replace("        host.SoundPlayer?.PlaySfx(soundId);", f"        if (item != 0x{arg}) {{ host.SoundPlayer?.PlaySfx(soundId); }}", 1))
        return [ii]
    if kind == "noemit":
        subprocess.check_call([sys.executable, "-B", os.path.join(REPO, "docs", "plan-e20-annexe", "e20-h1", "t0", "removal", "noemit.py"), arg])
        return [hh]
    raise SystemExit("unknown mutation " + mid)


def main():
    mid = sys.argv[1]
    os.makedirs(OUT, exist_ok=True)
    files = mutate(mid)
    try:
        tests = os.path.join(REPO, "Alundra.Tests")
        b = subprocess.run(["dotnet", "build", "-c", "Release", f"-p:CustomAfterMicrosoftCommonTargets={SKIP}"], cwd=tests, capture_output=True, text=True)
        if b.returncode != 0:
            print("BUILD FAILED", b.stdout[-2000:])
            sys.exit(2)
        t = subprocess.run(["dotnet", "test", "-c", "Release", "--no-build", f"-p:CustomAfterMicrosoftCommonTargets={SKIP}", "--filter", FILTER, "--blame-hang-timeout", "60s"], cwd=tests, capture_output=True, text=True, encoding="utf-8", errors="replace")
        text = t.stdout
        failed = sorted(set(re.sub(r"\s*\[[^\]]*\]\s*$", "", m.group(2)) for m in re.finditer(r"^  (\S+) (Alundra\.Tests\.[^\r\n]+)$", text, re.M) if m.group(1) != "at"))
        open(os.path.join(OUT, mid + ".failed.txt"), "w", encoding="utf-8").write("\n".join(failed) + "\n")
        last = [l for l in text.splitlines() if l.strip()][-1]
        open(os.path.join(OUT, mid + ".summary.txt"), "w", encoding="utf-8").write(last + "\n")
        print(mid, len(failed), last)
    finally:
        for f in files:
            subprocess.check_call(["git", "-C", REPO, "checkout", "--", os.path.relpath(f, REPO)])
        d = subprocess.run(["git", "-C", REPO, "diff", "--quiet", "--"] + [os.path.relpath(f, REPO) for f in files])
        print("diff after restore:", "empty" if d.returncode == 0 else "NOT EMPTY")


main()
