import re, subprocess, sys, shutil, os, filecmp

REPO = "D:/development/repo/alundra-casaengine-project-converter"
SK = "C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets"
BACKUP = "C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/h4f1t2/backup"
OUT = REPO + "/docs/plan-e20-annexe/e20-h4f1/t2/mutants"
FILTER = "|".join("FullyQualifiedName~" + n for n in [
    "WaterTome1", "NativeSpriteRegistryTests", "LiftableAiRegistrationTests", "ChargedArrowAiTests", "WaveSwordLifeTests",
    "BallFlamesTests", "WindTome1ProductionTests", "WindTome1AiTests", "HeroItemUseTests", "InstantItemsProductionTests"])

PM = "Alundra/Hero/PlayerManager.cs"
REG = "Alundra/Ai/NativeSpriteRegistry.cs"
WT = "Alundra/Ai/Items/WaterTome1Ai.cs"


def sub1(text, pattern, repl):
    new, n = re.subn(pattern, repl, text, count=0)
    assert n == 1, (pattern, n)
    return new


def m1(files):
    files[REG] = sub1(files[REG], r"        WaterTome1Ai\.Register\(registry\);\r?\n", "")


def m2_start(t):
    return sub1(t, r" \|\| item == WaterTome1Item \? TomeStart", " ? TomeStart")


def m2_drive(t):
    return sub1(t, r"item == WaterTome1Item \? WaterTome1Ai\.Drive\(player\) : ", "")


def m3_cancel(t):
    return sub1(t, r"        else if \(item == WaterTome1Item\)\r?\n        \{\r?\n            WaterTome1Ai\.Cancel\(player\);\r?\n        \}\r?\n", "")


def m2(files):
    files[PM] = m3_cancel(m2_drive(m2_start(files[PM])))


def m3(files):
    files[PM] = m3_cancel(files[PM])


def at_body(t, signature, inject):
    return sub1(t, r"(" + signature + r"\r?\n    \{\r?\n)", lambda m: m.group(1) + inject + "\n")


def m4(files):
    files[WT] = at_body(files[WT], r"    internal static void Cancel\(EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count\)", "        if (count > int.MinValue)\n        {\n            return;\n        }\n")


def m5(files):
    files[WT] = at_body(files[WT], r"    internal static int Drive\(EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count\)", "        if (count > int.MinValue)\n        {\n            return 0;\n        }\n")


ORB = r"    internal static void OrbTick\(EntityScriptProxy orb, EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count, bool inclusiveBound, int sortThreshold, bool held, bool releaseOnce\)"


def m6(files):
    files[WT] = at_body(files[WT], ORB, "        if (count > int.MinValue)\n        {\n            return;\n        }\n")


def m7(files):
    files[WT] = at_body(files[WT], ORB, "        releaseOnce = false;\n")


MUTANTS = {
    "m1_register_removed": (m1, [REG]),
    "m2_three_entries_back_to_stub": (m2, [PM]),
    "m3_cancel_entry_back_to_stub": (m3, [PM]),
    "m4_cancel_neutralised": (m4, [WT]),
    "m5_drive_neutralised": (m5, [WT]),
    "m6_orbtick_neutralised": (m6, [WT]),
    "m7_releaseonce_ignored": (m7, [WT]),
}


def run(cmd, **kw):
    return subprocess.run(cmd, shell=True, capture_output=True, text=True, encoding="utf-8", errors="replace", **kw)


def main():
    name = sys.argv[1]
    fn, paths = MUTANTS[name]
    os.makedirs(BACKUP, exist_ok=True)
    os.makedirs(OUT, exist_ok=True)
    files = {}
    for p in paths:
        shutil.copyfile(REPO + "/" + p, BACKUP + "/" + os.path.basename(p))
        files[p] = open(REPO + "/" + p, encoding="utf-8", newline="").read()
    try:
        fn(files)
        for p, t in files.items():
            open(REPO + "/" + p, "w", encoding="utf-8", newline="").write(t)
        d = run("git -C " + REPO + " diff --stat -- " + " ".join(paths))
        b = run(f'dotnet build {REPO}/Alundra.Tests -c Release -p:CustomAfterMicrosoftCommonTargets={SK}')
        ok = "0 Erreur(s)" in b.stdout
        lines = [f"mutant {name}", d.stdout, "build ok: " + str(ok)]
        if ok:
            t = run(f'dotnet test {REPO}/Alundra.Tests -c Release --no-build -p:CustomAfterMicrosoftCommonTargets={SK} --blame-hang-timeout 60s --filter "{FILTER}"')
            for l in t.stdout.splitlines():
                l = l.strip()
                if l.startswith("Échoué ") or l.startswith("Échoué!") or l.startswith("Réussi!"):
                    lines.append(l)
        else:
            lines.append(b.stdout[-1500:])
    finally:
        for p in paths:
            shutil.copyfile(BACKUP + "/" + os.path.basename(p), REPO + "/" + p)
    same = all(filecmp.cmp(BACKUP + "/" + os.path.basename(p), REPO + "/" + p, shallow=False) for p in paths)
    lines.append("restored, cmp identical: " + str(same))
    out = "\n".join(lines)
    open(OUT + "/" + name + ".txt", "w", encoding="utf-8").write(out + "\n")
    print(out)


main()
