"""Real mutants of the removal proof of E20.h3c T2: python -B apply.py <repo> <M1|M2>   (revert with git checkout -- <file>)."""
import sys

repo, name = sys.argv[1], sys.argv[2]


def edit(path, pairs):
    s = open(path, encoding="utf-8", newline="").read()
    nl = "\r\n" if "\r\n" in s else "\n"
    for old, new in pairs:
        old, new = old.replace("\n", nl), new.replace("\n", nl)
        assert s.count(old) == 1, (path, old[:60], s.count(old))
        s = s.replace(old, new)
    open(path, "w", encoding="utf-8", newline="").write(s)


if name == "M1":
    # the three branches 0x1F of PlayerManager removed: the Circle with the beans is the silent stub again.
    edit(repo + "/Alundra/Hero/PlayerManager.cs", [
        ("item == BeansItem ? BeansAi.Start(player) : ", ""),
        ("item == BeansItem ? BeansAi.Drive(player) : ", ""),
        ("        else if (item == BeansItem)\n        {\n            BeansAi.Cancel(player);\n        }\n", ""),
    ])
elif name == "M2":
    # the enrolment in the registry of production removed.
    edit(repo + "/Alundra/Ai/NativeSpriteRegistry.cs", [("        BeansAi.Register(registry);\n", "")])
else:
    raise SystemExit("unknown mutant " + name)
