# E20.h1 - the five instant items (herb, L potion, extract, cure ale, S potion) (2026-10-18)

Provenance: read-only discovery of 2026-10-18 for `docs/plan-e20-heros.md` section 1.30.5, while the DLL restructuring waits for the author.
Repository read at `e8087d74` (the critic at `317b3360`; no change under `Alundra/`, `Alundra.Tests/` or `tools/` between them); binary
`ALUN_CD.EXE` (France), SHA-1 `a705f8dab665645af5dfaf8fb348c7926b5caa58`. Nothing in the repository or the binary was changed.

- `disc/`: the discovery (`report.md`, the agent's final message, kept verbatim, in French) and its oracle (`oracle/`: listings, the vector
  generator and replay, the model and its 141 mutants, the 30 world keys with the slot index written and the per-frame step, the 80-state scan,
  the Start + Select replay; `bash oracle/run_all.sh` regenerates everything in `oracle/out/`).
- `critic/`: an independent adversarial critic with its own loader, listings, MIPS interpreter (`c_cpu.py`) and model (`c_keycheck.py`)
  (`check.md`, its final message). **Its verdict prevails**: every behaviour fact CONFIRMED; one P2 (15 inventory-table-size vectors cannot be
  adapted) and P3/P4 corrections, applied in the plan; deep water and walking measured (`c_swim.py`, `c_move.py`, `out/`). `rerun/oracle_copy/`
  is its working copy of the discovery's harness (its scripts import it); the full rerun output (`rerun/oracle_full/`) is left out, its
  checksums being identical to `disc/oracle/out/SHA1SUMS_vectors_keys.txt`.

The scripts read the binary at the absolute path they name (outside the repository) and write next to themselves: rerun them from a copy, never
in place. `SHA1SUMS` lists every file here.

## T0 (2026-10-29, `t0/`, no code)

`t0/results.md` is the report of the task T0 of `docs/plan-e20-heros.md` section 1.30.5 at the starting HEAD `1d3b049f`; `t0/SHA1SUMS` lists its files. Contents: `predictions.md` (written before the probes and before the comparison of the traces), `key_facts.py`/`key_facts.txt`/`expected.json` (the expected values, read in the keys), `keys_h1_t0.py` and `keys/` (the six added keys and the manifests of the 36 keys, two runs), `probes/` (the throwaway probes P1 to P5 and the vector replay as `.cs.txt`, their rows in `out/`, the comparator `cmp_probe.py` and its output), `adapter_scan.py`/`adapter_scan.txt`/`vector_classes.tsv` (the adapter below), `removal/` (the real mutations of `HeroHeals.cs` that give the tests which observe the effects of each body), `list_e.md`, `census.md` (the three switches), `replay/` (the reruns of the oracle and of the critic's replay), `suite/` (the seven partitions of the suite).

**The adapter of D-H1-7 (addresses of the vectors to members of the DLL)**, verified on every address of the 2 267 vectors of the five starts and the six heals (0 unmapped, `t0/adapter_scan.txt`):

| Octets of the vector | Member of the DLL |
|---|---|
| `0x80127D30 + 0x14`, `+0x18` (and `0x801E4000 + ...` when a0 is another entity) | `EntityScriptProxy.Hp`, `HpMax` (a second proxy for a0 other than the hero) |
| `0x80127D30 + 0x114`, `+0x118`, `+0x11C` | `PosX`, `PosY`, `PosZ + 1` |
| `[0x80176318]` then `+0`, `+2`, `+4`, `+6` | `PlayerStats.Hp`, `HpMax`, `Mp`, `MpMax` (only `Mp` and `MpMax` are read or written by these vectors) |
| `[0x8017631C] + 4 * item + 2`, `[0x8017638C]` | `GameState.NumberOfItems[2 * item + 1]`, `PlayerManager.ItemsCount` (`0x63` = 99) |
| `0x80098708` | `GameRandom.RandomSeed` (the low 32 bits) |
| the objects the hook `0x8003BDD8` hands out (`0x801E8000 + 0x100 k`) | the `EffectSlot`s created: `+0x3C/40/44` to `X/Y/Z`, `+0x54/58/5C` to `ForceX/Y/Z`; the hook is `reservoir.Create(false, 14, animation, x, y, z)` |
| the tables `0x80023654`, `0x80023694` | `NativeEffects.BurstTableX`, `BurstTableY` |
| `0x80127164`, `0x8012715C`, `0x80127160` (dispatcher) | `ItemInUse`, `ItemUseCounter`, `ItemUsePhase` of h0a |
| the hooks `0x800490FC`, `0x8004E0F8`, the other starts | `PlaySfx`, `SetItemIdFromCurrentItemId`, the stubs of h0a |

**Vectors marked "binary only" (`t0/vector_classes.tsv`, one line per vector)**: `table_size` (15: the table size `[0x8017638C]` varies; the DLL has the constant 99), `a0_not_hero` (18: the bodies take the hero alone), and, proposed by T0 as a finding, `pool_nonprefix` (865: the hook answers a creation after a refusal, which no reservoir does; the 1 369 others are replayable). The Z of an effect is the same number in the DLL as in the binary (the creation takes `PosZ + 1`); the hero's own `PosZ` is the binary's minus 1.

## Correction after the verification (F1, pool_nonprefix)

The verifier refused the third binary-only class as a skip. Fix: (v1)/(v2) no longer skip the 865 `pool_nonprefix` vectors; they compare them on every output that does not depend on the pool (the answer, the life, the magic, the count, the sounds in order), and skip only the effects created and the generator (the number of sparkle draws follows the creations obtained). Counts pinned in the tests: replayed in full 298/159/163/138/137/137 (heals) and 72/58/37/114/56 (starts), compared partially 0/139/135/160/161/161 and 0/14/7/72/16. Real mutation (SmallPotion minimum 10 to 11): 12 vectors red with the full replay only, 17 with the partial comparison, so the 5 added reds come from the `pool_nonprefix` vectors. The class itself (D-H1-7 amendment) is still for the main session to record; the tests no longer depend on that decision for the outputs that the pool does not touch.
