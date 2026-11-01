# E20.h3e0b T2: results (2026-11-01)

T2 of E20.h3e0b (`docs/plan-e20-heros.md` section 1.30.4b2, revision 1.1). Branch `chantier/theme2-attaques-objets`, HEAD of departure `3807a17d` (T1 code commit). Nothing under `CasaEngineMonogame/`, `alundra-datas-analyser/`, `data-extracted/`, `tools/` changed; `alundra-project/` only received the Debug DLL deposit.

## The ADR

`docs/decisions/0121-the-bomb-and-the-bean-take-part-in-the-tick-of-their-birth-the-h3-keys-were-made-without-the-slot-index.md`, index updated. The number was recounted on all the branches (`git branch -a`, `ls-tree docs/decisions/`): the highest is 0120, so 0121.

## The replay

`H3e1T0ProbeTests.cs.txt` put back in `Alundra.Tests/Arcs/` for the replay and removed (`replay.sh`; 34 probe tests passed, `probes_run.txt`). `cmp_dll_key.py` on the twelve departures of `h3e0/disc/exp.sh` against `../keys/m10/`: `cmp_dll_key.txt`. Compared with `../disc/cmp_dll_seeded_keys.txt` with the line ends normalised (`diff --strip-trailing-cr`): **identical** (empty diff, 58 lines).

## The suite

Seven disjoint partitions (`suite/part.sh`, outputs `suite/partN.Release.txt` and `partN.Debug.txt`), `--blame-hang-timeout 60s`, `--no-build`, in the foreground. Release with the neutralised copy (`skipcopy.targets` on the build and the tests), then Debug built last (deposits the DLL).

| partition | Release passed/failed | Debug passed/failed |
|---|---|---|
| 1 `Ai.Objects.` | 643 / 0 | 643 / 0 |
| 2 `Ai.Projectiles.` | 332 / 0 | 332 / 0 |
| 3 the rest of `Ai.` | 812 / 0 | 812 / 0 |
| 4 `Hero.Hero*` | 1923 / 0 | 1923 / 0 |
| 5 the rest of `Hero.` | 924 / 0 | 924 / 0 |
| 6 `Arcs.`, `Audio.`, `Cameras.`, `Cells.`, `Combat.`, `Dialogues.`, `Entities.`, `Events.` | 2290 / 0 | 2290 / 0 |
| 7 the rest | 2459 / 0 | 2459 / 0 |
| **total** | **9383 / 0** | **9383 / 0** |

Same counts as the HEAD of departure of T0 and as T1. `git diff --ignore-cr-at-eol -- docs/` empty after the suites (the four `docs/hero-trace-389-*.txt` rewritten in their line ends were restored by `git checkout`, never indexed); `docs/intro-trace-389.txt` without diff.

`cmp` of `Alundra/bin/Debug/net9.0-windows/Alundra.dll` and `.pdb` against `alundra-project/`: identical. `python -B tools/dll-structure/check_names.py --rules`: 0 finding (one old warning, `TextBoxGpu.cs`).

The mutations M1 and M2 are T3 (the verifiers); not run here.
