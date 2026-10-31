"""E20.h4e2 T2 - the proof of removal of the plan (section 1.31.8, Acceptance), by real mutations applied by script and restored from byte copies.
usage: python -B retrait.py OUT_DIR FILTER id1 id2 ...   (no ids = list them)
For each mutant: build Release (skipcopy), run the tests selected by FILTER, write the red test names to OUT_DIR/<id>.red.txt and a line to OUT_DIR/summary.txt."""
import subprocess
import sys
import re

R = "D:/development/repo/alundra-casaengine-project-converter/"
TESTS = R + "Alundra.Tests"
SK = "C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets"
PM = R + "Alundra/Hero/PlayerManager.cs"
REG = R + "Alundra/Ai/NativeSpriteRegistry.cs"
AI = R + "Alundra/Ai/Items/WindTome2Ai.cs"

START = ("item == WindTome1Item || item == WindTome2Item ? TomeStart(player, item)", "item == WindTome1Item ? TomeStart(player, item)")
DRIVER = ("item == WindTome2Item ? WindTome2Ai.Drive(player) : item == SandCapeItem", "item == SandCapeItem")
CANCEL = ("        else if (item == WindTome2Item)\n        {\n            WindTome2Ai.Cancel(player);\n        }\n", "")

MUTANTS = {
    "register_removed": [(REG, "        WindTome2Ai.Register(registry);\n", "")],
    "three_entries_stubs": [(PM,) + START, (PM,) + DRIVER, (PM,) + CANCEL],
    "cancel_entry_stub": [(PM,) + CANCEL],
    "cancel_neutralised": [(AI, "Func<bool, int, int, int, int, int, EffectSlot?> create)\n    {", "Func<bool, int, int, int, int, int, EffectSlot?> create)\n    {\n        if (hero is not null) { return; }")],  # the overload with the count: the entry of the item and the vectors both go through it
    "drive_neutralised": [(AI, "    internal static int Drive(EntityScriptProxy hero)\n    {", "    internal static int Drive(EntityScriptProxy hero)\n    {\n        if (hero is not null) { return 0; }")],
    "tornado_tick_neutralised": [(AI, "var type = (tornado.CurrentAttack?.Attribute ?? 0) & 0xF;", "if (entities.Count >= 0) { return; }\n        var type = (tornado.CurrentAttack?.Attribute ?? 0) & 0xF;")],
}


def run(cmd, cwd, timeout=590):
    return subprocess.run(cmd, cwd=cwd, shell=True, capture_output=True, text=True, encoding='utf-8', errors='replace', timeout=timeout)


def main():
    out, flt, ids = sys.argv[1], sys.argv[2], sys.argv[3:]
    if not ids:
        print("\n".join(MUTANTS))
        return
    files = {f for edits in MUTANTS.values() for f, *_ in edits}
    originals = {f: open(f, "rb").read() for f in files}
    log = open(out + "/summary.txt", "a", encoding="utf-8")
    try:
        for mid in ids:
            texts = {f: originals[f].decode("utf-8") for f in files}
            crlf = {f: "\r\n" in texts[f] for f in files}
            texts = {f: t.replace("\r\n", "\n") for f, t in texts.items()}
            ok = True
            for f, old, new in MUTANTS[mid]:
                if texts[f].count(old) != 1:
                    log.write(f"{mid}: PATTERN COUNT {texts[f].count(old)} in {f} - not applied\n")
                    ok = False
                    break
                texts[f] = texts[f].replace(old, new)
            if not ok:
                log.flush()
                continue
            for f in {e[0] for e in MUTANTS[mid]}:
                t = texts[f].replace("\n", "\r\n") if crlf[f] else texts[f]
                open(f, "wb").write(t.encode("utf-8"))
            b = run(f'dotnet build -c Release -p:CustomAfterMicrosoftCommonTargets={SK} 2>&1 | grep -E " error " | sort -u | head -3', TESTS)
            if b.stdout.strip():
                log.write(f"{mid}: BUILD ERROR {b.stdout.strip()[:300]}\n")
            else:
                t = run(f'dotnet test -c Release --no-build -p:CustomAfterMicrosoftCommonTargets={SK} --filter "{flt}" --blame-hang-timeout 60s 2>&1', TESTS)
                summary = [l for l in t.stdout.splitlines() if re.search(r"total\s*:\s*\d+", l)]
                fails = sorted({re.sub(r"\s*\[.*$", "", l.strip()[len("Échoué "):]) for l in t.stdout.splitlines() if l.strip().startswith("Échoué ") and not l.strip().startswith("Échoué!")})
                open(f"{out}/{mid}.red.txt", "w", encoding="utf-8").write("\n".join(fails) + "\n")
                log.write(f"{mid}: {summary[-1].strip() if summary else 'NO SUMMARY'}\n")
            log.flush()
            for f in files:
                open(f, "wb").write(originals[f])
    finally:
        for f in files:
            open(f, "wb").write(originals[f])
        log.close()


main()
